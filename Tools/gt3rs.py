"""Original 992 GT3 RS approximation, authored in Blender; no downloaded car meshes.
Run: blender --background --factory-startup --disable-autoexec --python Tools/gt3rs.py
Coordinates below match the game's metres, Y up, Z forward. FBX uses the existing
project conversion and Unity's (-1,1,1) model root. Keep cockpit/physics untouched.
"""
import bpy, bmesh, math, pathlib, json
from mathutils import Vector
ROOT = pathlib.Path(__file__).resolve().parents[1]
OUT = ROOT/'InfiniteGT3/Assets/Art/Models'
SOURCE = ROOT/'ArtSource'; SOURCE.mkdir(exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
def cv(p): return (p[0],-p[2],p[1])
def material(name,c,metal=0,rough=.4):
    m=bpy.data.materials.new(name); m.diffuse_color=(*c,1); m.use_nodes=True
    p=m.node_tree.nodes.get('Principled BSDF'); p.inputs['Base Color'].default_value=(*c,1)
    p.inputs['Metallic'].default_value=metal; p.inputs['Roughness'].default_value=rough
    return m
paint=material('RS Ice Silver',(.62,.68,.72),.75,.25)
carbon=material('RS Carbon',(.018,.023,.028),.35,.32)
black=material('RS Recess',(.006,.009,.012),0,.65)
red=material('RS Guards Red',(.65,.014,.008),.25,.29)
metal=material('RS Titanium',(.29,.31,.34),.85,.25)
glass=material('RS Rear Glass',(.018,.045,.06),.25,.18)
white=material('RS LED',(.8,.91,1),.2,.15)
tail=material('RS Tail LED',(.7,.006,.003),.2,.2)
seatmat=material('RS Seat Fabric',(.018,.02,.023),0,.87)
def mesh(name,vs,faces,mat,smooth=True):
    me=bpy.data.meshes.new(name); me.from_pydata([cv(v) for v in vs],[],faces); me.update()
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces)); bm.to_mesh(me); bm.free()
    ob=bpy.data.objects.new(name,me); bpy.context.collection.objects.link(ob); ob.data.materials.append(mat)
    for p in me.polygons:p.use_smooth=smooth
    return ob
def cube(name,p,size,mat,bevel=.015):
    bpy.ops.mesh.primitive_cube_add(size=1,location=cv(p)); ob=bpy.context.object; ob.name=name
    ob.scale=(size[0],size[2],size[1]); bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    ob.data.materials.append(mat)
    if bevel:
        md=ob.modifiers.new('Manufactured edge radii','BEVEL'); md.width=bevel; md.segments=3
        ob.modifiers.new('Panel normals','WEIGHTED_NORMAL')
    return ob
def rod(name,a,b,r,mat,vertices=16):
    a,b=Vector(cv(a)),Vector(cv(b)); bpy.ops.mesh.primitive_cylinder_add(vertices=vertices,radius=r,depth=(b-a).length,location=(a+b)/2)
    ob=bpy.context.object;ob.name=name;ob.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler();ob.data.materials.append(mat)
    for p in ob.data.polygons:p.use_smooth=len(p.vertices)==4
    return ob
def line(name,pts,r,mat):
    cu=bpy.data.curves.new(name,'CURVE');cu.dimensions='3D';cu.resolution_u=12;cu.bevel_depth=r;cu.bevel_resolution=3
    sp=cu.splines.new('BEZIER');sp.bezier_points.add(len(pts)-1)
    for b,p in zip(sp.bezier_points,pts): b.co=cv(p);b.handle_left_type='AUTO';b.handle_right_type='AUTO'
    ob=bpy.data.objects.new(name,cu);bpy.context.collection.objects.link(ob);ob.data.materials.append(mat);return ob
def ellipsoid(name,p,size,mat):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=40,ring_count=20,location=cv(p));ob=bpy.context.object;ob.name=name
    ob.scale=(size[0],size[2],size[1]);ob.data.materials.append(mat)
    for face in ob.data.polygons:face.use_smooth=True
    return ob
def cut(ob,cutter,label):
    bpy.context.view_layer.objects.active=ob;md=ob.modifiers.new(label,'BOOLEAN');md.operation='DIFFERENCE';md.object=cutter
    bpy.ops.object.modifier_apply(modifier=md.name);bpy.data.objects.remove(cutter,do_unlink=True)
def extrude_side(name,points,x,thick,mat):
    vs=[(xx,y,z) for xx in [x-thick/2,x+thick/2] for y,z in points];n=len(points)
    faces=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    ob=mesh(name,vs,faces,mat,False);md=ob.modifiers.new('Aero edge bevel','BEVEL');md.width=.006;md.segments=3;ob.modifiers.new('Aero normals','WEIGHTED_NORMAL');return ob
# Longitudinal section loft. Model only one half, then use a welded Mirror modifier.
# z, half-width, centre height, shoulder height. Flared fenders rise around each axle.
sections=[(-2.34,.67,.49,.50),(-2.29,.82,.62,.64),(-2.13,.92,.73,.75),(-1.84,.985,.81,.87),(-1.40,1.015,.84,.91),(-1.077,1.02,.84,.91),(-.70,.955,.78,.78),(-.22,.90,.72,.73),(.35,.895,.72,.73),(.72,.925,.73,.79),(1.10,.975,.70,.87),(1.38,.98,.66,.88),(1.72,.95,.60,.81),(2.02,.88,.51,.65),(2.25,.80,.42,.51),(2.37,.66,.34,.38)]
vs=[];faces=[]
for z,w,h,sh in sections:
    vs.extend([(0,h,z),(.36*w,h+.006,z),(.64*w,h*.6+sh*.4,z),(.82*w,sh,z),(.96*w,sh-.055,z),(w,.47,z),(w*.995,.29,z),(.93*w,.19,z),(0,.19,z)])
n=9
for i in range(len(sections)-1):
    for j in range(n-1):a=i*n+j;faces.append((a,a+1,a+n+1,a+n))
faces+=[tuple(range(n-1,-1,-1)),tuple((len(sections)-1)*n+j for j in range(n))]
body=mesh('RS symmetric widebody',vs,faces,paint)
md=body.modifiers.new('Welded centre symmetry','MIRROR');md.use_clip=True
md=body.modifiers.new('Continuous coachwork subdivision','SUBSURF');md.levels=2
# Keep the editable half-loft as a hidden source copy before destructive arch cuts.
source=body.copy();source.data=body.data.copy();bpy.context.collection.objects.link(source);source.name='SOURCE half loft - Mirror and Subdivision';source.hide_render=True;source.hide_set(True)
bpy.context.view_layer.objects.active=body
for md in list(body.modifiers):bpy.ops.object.modifier_apply(modifier=md.name)
for z,r in [(1.38,.412),(-1.077,.431)]:
    for side in [-1,1]:
        bpy.ops.mesh.primitive_cylinder_add(vertices=96,radius=r,depth=.55,location=cv((side*.96,.36,z)),rotation=(0,math.pi/2,0))
        cut(body,bpy.context.object,'Open wheel arch')
# Cabin space must not cut through the retained dashboard or obstruct first-person view.
cutter=cube('Cabin cutter',(0,1.1,-.32),(1.59,1.65,2.35),black,0);cut(body,cutter,'Open passenger cell')
for side in [-1,1]:
    cut(body,cube('Intake cutter',(side*.59,.35,2.21),(.40,.23,.44),black,.04),'Front cooling opening')
    cut(body,cube('Rear intake cutter',(side*.66,.40,-2.25),(.38,.20,.42),black,.04),'Rear cooling opening')
cut(body,cube('Centre inlet cutter',(0,.305,2.30),(.77,.16,.34),black,.035),'Central cooling opening')
md=body.modifiers.new('Panel edge radius','BEVEL');md.width=.005;md.segments=2;body.modifiers.new('Body normals','WEIGHTED_NORMAL')
# Hood skin and cut-through radiator nostrils.
hood=mesh('Bonnet cowl',[(-.55,.754,.79),(.55,.754,.79),(.55,.735,.91),(-.55,.735,.91)],[(0,1,2,3)],paint)
md=hood.modifiers.new('Bonnet skin','SOLIDIFY');md.thickness=.015
for s in [-1,1]:
    # Black outlets follow the descending bonnet; raised splitters throw air aside.
    mesh('Radiator outlet',[(s*.13,.764,.86),(s*.49,.764,.86),(s*.43,.696,1.34),(s*.16,.696,1.34)],[(0,1,2,3)],black)
    for j in range(6):
        z=.91+j*.066;y=.773-(z-.86)*.14
        cube('Outlet louvre',(s*.31,y,z),(.29,.015,.022),carbon,.003)
    line('Bonnet outlet fence',[(s*.50,.745,.83),(s*.49,.74,1.03),(s*.44,.67,1.37)],.018,carbon)
    # Panel gap curves, fender gills and large slotted arch extractors.
    line('Bonnet shut line',[(s*.57,.748,.82),(s*.54,.686,1.3),(s*.48,.52,2.13)],.0025,black)
    for j in range(5):cube('Front fender extraction',(s*.81,.872-j*.007,1.06+j*.065),(.15,.019,.033),carbon,.004)
    extrude_side('Front arch trailing blade',[(.78,.93),(.34,.81),(.23,.76),(.25,.65),(.73,.80)],s*.973,.03,carbon)
    extrude_side('Rear arch leading blade',[(.76,-.61),(.25,-.57),(.23,-.43),(.66,-.46)],s*.978,.032,carbon)
    line('Door shut line',[(s*.907,.728,.61),(s*.908,.32,.54),(s*.91,.30,-.63),(s*.94,.76,-.75)],.003,black)
    cube('Flush door release',(s*.934,.745,-.55),(.024,.029,.16),carbon,.01)
    cube('Carbon sill',(s*.92,.21,.04),(.16,.082,1.65),carbon,.025)
    cube('Red sill pinstripe',(s*1.002,.245,.04),(.007,.018,1.62),red,.003)
    # Deep front bumper intakes, outer flicks and four-point headlamp signature.
    cube('Front outer intake',(s*.59,.35,2.07),(.38,.22,.05),black,.04)
    for j in range(6):cube('Front cooling grille',(s*.62,.275+j*.028,2.24),(.27,.008,.009),metal,.002)
    extrude_side('Front aero canard',[(.48,2.15),(.35,2.28),(.29,1.92),(.33,1.76)],s*.876,.035,carbon)
    # Tilt the oval lamp up and rearward like the 911 fender crown.
    lamp=ellipsoid('Headlamp black surround',(s*.69,.647,1.965),(.172,.032,.22),black);lamp.rotation_euler.x=math.radians(50)
    lamp=ellipsoid('Headlamp lens',(s*.69,.661,1.984),(.15,.022,.195),glass);lamp.rotation_euler.x=math.radians(50)
    for dx in [-.057,.057]:
        for dz in [-.077,.077]:
            # Single-sided LEDs face forwards/upwards. Their backs must not glare
            # into the driver's eyes through the transparent lens approximation.
            theta=math.radians(50);cy=.661+math.cos(theta)*.027+math.sin(theta)*dz;cz=1.984+math.sin(theta)*.027-math.cos(theta)*dz
            mesh('Headlight LED',[(s*.69+dx+xx,cy+math.sin(theta)*tt,cz-math.cos(theta)*tt) for xx,tt in [(-.025,-.014),(.025,-.014),(.025,.014),(-.025,.014)]],[(0,1,2,3)],white,False)
    # Rear cooling mouths, light bar and centred dual exhausts.
    cube('Rear bumper outlet',(s*.66,.40,-2.12),(.37,.19,.06),black,.04)
    for j in range(5):cube('Rear outlet grille',(s*.69,.34+j*.025,-2.257),(.25,.007,.009),metal,.002)
    rod('Exhaust titanium',(s*.145,.265,-2.21),(s*.145,.265,-2.40),.062,metal,32)
    rod('Exhaust dark bore',(s*.145,.265,-2.397),(s*.145,.265,-2.406),.049,black,32)
cube('Front centre inlet',(0,.308,2.155),(.75,.14,.04),black,.035)
cube('Front splitter',(0,.181,2.135),(1.92,.038,.56),carbon,.07)
cube('Rear diffuser',(0,.195,-2.14),(1.76,.055,.49),carbon,.035)
for x in [-.76,-.48,-.28,.28,.48,.76]:cube('Diffuser strake',(x,.135,-2.20),(.022,.145,.40),carbon,.004)
line('Continuous rear light strip',[(-.86,.671,-2.22),(-.59,.681,-2.285),(0,.688,-2.335),(.59,.681,-2.285),(.86,.671,-2.22)],.014,tail)
cube('Reverse LED',(0,.41,-2.355),(.18,.026,.018),white,.005)
# Rounded roof surface, descending rear screen and C pillars; front and door glass
# remain open like the existing cockpit, avoiding dark transparent sorting overlays.
roof_sections=[(-.13,.70,1.51),(-.31,.74,1.545),(-.72,.75,1.55),(-1.04,.73,1.53),(-1.23,.70,1.505),(-1.61,.68,1.495)]
vs=[];faces=[]
for z,w,h in roof_sections:
    for j in range(17):x=-1+j/8;vs.append((x*w,h-.065*x*x,z))
for i in range(len(roof_sections)-1):
    for j in range(16):a=i*17+j;faces.append((a,a+1,a+18,a+17))
roof=mesh('Carbon double curvature roof',vs,faces,carbon);md=roof.modifiers.new('Roof subdivision','SUBSURF');md.levels=2;md=roof.modifiers.new('Roof thickness','SOLIDIFY');md.thickness=.014
mesh('Rear screen',[(-.59,1.436,-1.61),(.59,1.436,-1.61),(.65,.868,-2.02),(-.65,.868,-2.02)],[(0,1,2,3)],glass)
for s in [-1,1]:
    line('A pillar paint',[(s*.84,.79,.80),(s*.76,1.13,.33),(s*.70,1.445,-.14)],.025,paint)
    mesh('C pillar',[(s*.73,1.46,-1.04),(s*.68,1.43,-1.61),(s*.65,.86,-2.02),(s*.96,.85,-1.49),(s*.91,.85,-.90)],[(0,1,2,3,4)],paint)
    mesh('Quarter glass',[(s*.754,1.39,-1.05),(s*.921,.87,-.93),(s*.97,.87,-1.46),(s*.76,1.36,-1.42)],[(0,1,2,3)],glass)
    line('Roof airflow fin',[(s*.26,1.552,-.51),(s*.26,1.567,-.82),(s*.26,1.515,-1.34)],.012,carbon)
    for j in range(7):cube('Engine lid slat',(s*.27,.841-j*.008,-1.86-j*.035),(.42,.014,.018),carbon,.003)
    # Sculpted bucket seat, red harness straps and rear roll cage.
    seat=cube('Bucket seat back',(s*.38,.75,-1.06),(.46,.69,.16),seatmat,.085);seat.rotation_euler.x=math.radians(-10)
    cube('Bucket seat cushion',(s*.38,.39,-.72),(.43,.12,.52),seatmat,.05)
    cube('Bucket seat headrest',(s*.38,1.125,-1.125),(.27,.24,.105),seatmat,.05)
    for dx in [-.085,.085]:line('Red shoulder harness',[(s*.38+dx,1.18,-1.175),(s*.38+dx,.98,-.96),(s*.38+dx,.53,-.84)],.016,red)
    line('Roll cage hoop',[(s*.73,.37,-1.24),(s*.64,1.24,-1.24),(s*.48,1.32,-1.27)],.026,red)
rod('Roll cage cross bar',(-.62,1.25,-1.28),(.62,1.25,-1.28),.026,red)
rod('Roll cage diagonal',(-.62,.46,-1.29),(.60,1.24,-1.29),.023,red)
# Swan-neck side profiles supporting a two-plane wing, above the roof line.
for s in [-1,1]:
    extrude_side('Swan neck upright',[(.80,-1.92),(.82,-1.70),(1.47,-1.71),(1.60,-1.91),(1.60,-2.13),(1.52,-2.13),(1.50,-1.96),(1.39,-1.89)],s*.53,.033,carbon)
    extrude_side('Wing endplate',[(1.26,-1.88),(1.52,-1.88),(1.58,-2.37),(1.27,-2.37)],s*1.045,.022,carbon)
    cube('Endplate red accent',(s*1.06,1.405,-2.13),(.008,.035,.38),red,.007)
cube('Lower rear aerofoil',(0,1.32,-2.04),(2.09,.039,.36),carbon,.025)
flap=cube('RS_WingFlap',(0,1.535,-2.17),(2.06,.033,.32),carbon,.025)
# Preserve a real hinge origin; Unity binds this object rather than moving a merged body.
bpy.context.scene.cursor.location=cv((0,1.535,-2.035));bpy.context.view_layer.objects.active=flap;bpy.ops.object.select_all(action='DESELECT');flap.select_set(True);bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
def text_obj(name,text,p,size,mat,rotation):
    cu=bpy.data.curves.new(name,'FONT');cu.body=text;cu.align_x='CENTER';cu.size=size;cu.extrude=.0004
    ob=bpy.data.objects.new(name,cu);bpy.context.collection.objects.link(ob);ob.location=cv(p);ob.rotation_euler=rotation;ob.data.materials.append(mat);return ob
text_obj('Rear Porsche lettering','P O R S C H E',(0,.59,-2.345),.058,metal,(math.pi/2,0,math.pi))
text_obj('Rear GT3 RS badge','GT3 RS',(0,.515,-2.345),.054,metal,(math.pi/2,0,math.pi))
# Export batches static geometry by material, keeping named moving/emissive elements.
export_objects=[o for o in bpy.context.scene.objects if o!=source]
for ob in export_objects:
    bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob;bpy.ops.object.convert(target='MESH')
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.cube_project(cube_size=1);bpy.ops.object.mode_set(mode='OBJECT')
# Save a modelling master before batching. It retains descriptive individual parts.
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'GT3RS.blend'))
groups={}
for ob in export_objects:
    key=ob.name if ob.name in ['RS_WingFlap','Reverse LED'] else ob.data.materials[0].name
    groups.setdefault(key,[]).append(ob)
for key,objects in groups.items():
    if len(objects)==1:continue
    bpy.ops.object.select_all(action='DESELECT')
    for ob in objects:ob.select_set(True)
    bpy.context.view_layer.objects.active=objects[0];bpy.ops.object.join();objects[0].name=key+' body assembly'
bpy.ops.object.select_all(action='DESELECT')
for ob in bpy.context.scene.objects:
    if ob!=source and ob.type=='MESH':ob.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(OUT/'GT3RS.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False)
report={'blender':bpy.app.version_string,'source':'Original geometry; official Porsche photos used as visual reference only','meshes':len(bpy.context.selected_objects),'triangles':sum(len(p.vertices)-2 for o in bpy.context.selected_objects for p in o.data.polygons),'feature':'Separate RS_WingFlap hinge; existing Unity cockpit and all three mirrors retained'}
(ROOT/'Review/gt3rs-model.json').write_text(json.dumps(report,indent=2))
print('GT3RS_MODEL_EXPORTED',json.dumps(report))
# Presentation scene includes the already-authored cockpit, steering and wheels.
def import_old(name,location=(0,0,0),scale=1):
    before=set(bpy.context.scene.objects);bpy.ops.import_scene.fbx(filepath=str(OUT/name));objects=list(set(bpy.context.scene.objects)-before)
    pivot=bpy.data.objects.new('Preview '+name,None);bpy.context.collection.objects.link(pivot)
    for ob in objects:
        if ob.parent is None:ob.parent=pivot
        if ob.type=='MESH':
            for i,m in enumerate(ob.data.materials):
                if 'Alcantara' in m.name or 'Black polymer' in m.name:ob.data.materials[i]=seatmat
                elif 'Carbon' in m.name:ob.data.materials[i]=carbon
                elif 'silver' in m.name:ob.data.materials[i]=paint
                elif 'glass' in m.name or 'reflection' in ob.name or 'Mirror insert' in ob.name:ob.data.materials[i]=glass
    pivot.location=cv(location);pivot.scale=(scale,scale,scale);return pivot
import_old('Cockpit.fbx');import_old('Steering.fbx',(-.36,.67,-.08))
for x in [-.81,.81]:
    for z,r in [(1.38,.350),(-1.077,.367)]:import_old('GTWheel.fbx',(x,.36,z),r/.356)
floor=material('Studio floor',(.065,.083,.095),.1,.5);cube('Studio platform',(0,-.025,0),(200,.04,200),floor,0)
world=bpy.context.scene.world;world.color=(.15,.15,.15)
for name,loc,power,size in [('Key',(-3,6,4),2200,5),('Rim',(4,5,-3),2700,4),('Front',(1,3,5),1300,3)]:
    bpy.ops.object.light_add(type='AREA',location=cv(loc));ob=bpy.context.object;ob.name=name;ob.data.energy=power;ob.data.shape='DISK';ob.data.size=size;ob.rotation_euler=(Vector(cv((0,.6,0)))-ob.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=cv((-5.8,3.25,6.5)));cam=bpy.context.object;cam.rotation_euler=(Vector(cv((0,.74,0)))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=6.7
scene=bpy.context.scene;scene.camera=cam;scene.render.engine='CYCLES';scene.cycles.samples=32
scene.render.resolution_x=1400;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG';scene.render.filepath=str(ROOT/'Review/gt3rs-blender-front.png')
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'BlenderWork/GT3RS-review.blend'))
# A complete, directly openable assembly accompanies the unbatched modelling master.
# Studio objects are organized separately so the car is easy to select and inspect.
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.region_3d.view_perspective='CAMERA'
        area.spaces.active.shading.color_type='MATERIAL'
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/'GT3RS-Assembled.blend'))
bpy.ops.render.render(write_still=True)
cam.location=cv((5.6,2.9,-6.4));cam.rotation_euler=(Vector(cv((0,.78,-.25)))-cam.location).to_track_quat('-Z','Y').to_euler();scene.render.filepath=str(ROOT/'Review/gt3rs-blender-rear.png');bpy.ops.render.render(write_still=True)
