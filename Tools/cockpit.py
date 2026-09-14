import bpy, math, pathlib, json
from mathutils import Vector
ROOT=pathlib.Path('D:/InfiniteGT3'); OUT=ROOT/'InfiniteGT3/Assets/Art/Models'; OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
def mat(n,c,metal=0,rough=.5):
 m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);m.use_nodes=True;p=m.node_tree.nodes.get('Principled BSDF');p.inputs['Base Color'].default_value=(*c,1);p.inputs['Metallic'].default_value=metal;p.inputs['Roughness'].default_value=rough;return m
leather=mat('Alcantara',(.045,.049,.055),0,.88);carbon=mat('Carbon',(.029,.033,.037),.3,.36);metal=mat('Brushed aluminium',(.20,.22,.24),.85,.3);black=mat('Black polymer',(.007,.009,.012),0,.6);red=mat('Signal red',(.4,.013,.008),.1,.4);paint=mat('GT silver',(.3,.34,.36),.85,.2);glass=mat('Dark glass',(.026,.049,.064),.65,.15)
def cv(p):return (p[0],-p[2],p[1])
def smooth(o):
 for p in o.data.polygons:p.use_smooth=True
 return o
def cube(n,p,s,m,bevel=.01):
 bpy.ops.mesh.primitive_cube_add(size=1,location=cv(p));o=bpy.context.object;o.name=n;o.scale=(s[0],s[2],s[1]);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(m)
 if bevel:md=o.modifiers.new('Manufactured edges','BEVEL');md.width=bevel;md.segments=3;o.modifiers.new('Weighted normals','WEIGHTED_NORMAL')
 return o
def rod(n,a,b,r,m):
 a=Vector(cv(a));b=Vector(cv(b));bpy.ops.mesh.primitive_cylinder_add(vertices=16,radius=r,depth=(b-a).length,location=(a+b)/2);o=bpy.context.object;o.name=n;o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler();o.data.materials.append(m);return smooth(o)
def torus(n,p,r,t,m):
 bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=t,major_segments=64,minor_segments=12,location=cv(p),rotation=(math.pi/2,0,0));o=bpy.context.object;o.name=n;o.data.materials.append(m);return smooth(o)
# Sculpted dashboard with a rounded profile, dipping toward passenger door.
verts=[];faces=[]
profile=[(.61,.14),(.69,.13),(.77,.22),(.80,.42),(.77,.72),(.70,.84),(.59,.86),(.55,.38)]
for i in range(33):
 x=-.85+i/32*1.70;drop=.018*(abs(x)/.85)**3
 for y,z in profile:verts.append(cv((x,y-drop,z)))
for i in range(32):
 for j in range(8):a=i*8+j;b=i*8+(j+1)%8;faces.append((a,b,b+8,a+8))
mesh=bpy.data.meshes.new('Dashboard stitched form');mesh.from_pydata(verts,[],faces);mesh.update();o=bpy.data.objects.new('Dashboard',mesh);bpy.context.collection.objects.link(o);o.data.materials.append(leather);smooth(o);md=o.modifiers.new('Soft dashboard','SUBSURF');md.levels=2
cube('Carbon dashboard fascia',(0,.655,.205),(1.60,.16,.075),carbon,.035)
# Instrument binnacle and real mesh bezels; live faces are generated in Unity.
cube('Instrument hood',(-.36,.875,.36),(.69,.105,.26),leather,.049)
for x,r in [(-.36,.104),(-.59,.071),(-.13,.071)]:
 torus('Instrument bezel',(x,.80,.20),r,.009,metal);rod('Instrument black face',(x,.80,.198),(x,.80,.206),r*.95,black)
for x in [.25,.59]:
 cube('Vent recess',(x,.66,.154),(.245,.073,.025),black,.018)
 for k in range(6):cube('Vent blade',(x-.095+k*.038,.66,.137),(.008,.048,.009),metal,.002)
cube('Centre console',(.16,.48,-.06),(.31,.36,.57),leather,.045)
cube('Console carbon',(.16,.64,-.055),(.27,.022,.48),carbon,.018)
cube('PDK switch',(.16,.695,-.08),(.075,.095,.09),metal,.022)
for x in [.08,.16,.24]:rod('Console switch',(x,.65,.085),(x,.668,.085),.013,black)
# Steering wheel separate export, located at origin so Unity rotates it exactly.
all_cockpit=list(bpy.context.scene.objects)
wheel=[]
rim=torus('Wheel rim',(0,0,0),.174,.025,leather)
# A subtly flattened bottom and thicker thumb grips give the wheel a manufactured silhouette.
for vert in rim.data.vertices:
 if vert.co.y < -.145:vert.co.y=-.145+(vert.co.y+.145)*.32
wheel.append(rim)
for side in [-1,1]:
 wheel.append(cube('Thumb grip',(side*.15,.035,-.001),(.052,.082,.048),leather,.023))
 wheel.append(cube('Switch spoke',(side*.095,-.016,-.020),(.092,.062,.032),carbon,.015))
 for j in range(2):wheel.append(cube('Multifunction key',(side*(.075+j*.031),-.012,-.040),(.020,.023,.007),black,.004))
 wheel.append(torus('Mode selector bezel',(side*.089,-.052,-.037),.017,.003,metal))
 wheel.append(rod('Mode selector',(side*.089,-.052,-.038),(side*.089,-.052,-.046),.013,black))
wheel.append(cube('Wheel badge',(0,-.015,-.035),(.035,.044,.005),metal,.004))
wheel.append(cube('Wheel hub',(0,-.015,0),(.135,.105,.061),leather,.023))
for a,b in [((-.04,-.015,0),(-.15,.018,0)),((.04,-.015,0),(.15,.018,0)),((0,-.055,0),(0,-.149,0))]:wheel.append(rod('Wheel spoke',a,b,.014,metal))
wheel.append(cube('Top centre stitch',(0,.171,0),(.014,.042,.04),red,.002))
for x in [-.11,.11]:
 wheel.append(cube('Paddle',(x,0,.055),(.027,.12,.012),metal,.007));wheel.append(rod('Wheel control',(x*.64,-.026,-.04),(x*.64,-.026,-.048),.012,black))
def export(objects,name):
 # Merge by material to preserve the authored shape without hundreds of draw calls.
 groups={}
 for obj in list(objects):
  if obj.type!='MESH':continue
  if name=='Cockpit.fbx' and (obj.name=='Bonnet' or obj.name.startswith('Front fender')):
   objects.remove(obj);continue
  if name=='Cockpit.fbx' and obj.name.startswith(('Rear view reflection','Mirror insert')):continue
  bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
  bpy.ops.object.convert(target='MESH')
  # Give authored lofts and manufactured parts consistent UVs before material batching.
  bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.cube_project(cube_size=1.0);bpy.ops.object.mode_set(mode='OBJECT')
  key=obj.data.materials[0].name if len(obj.data.materials)==1 else obj.name
  groups.setdefault(key,[]).append(obj)
 for key,items in groups.items():
  if len(items)<2:continue
  bpy.ops.object.select_all(action='DESELECT')
  for obj in items:obj.select_set(True)
  bpy.context.view_layer.objects.active=items[0];bpy.ops.object.join();items[0].name=key+' assembly'
 objects=[obj for obj in bpy.context.scene.objects if obj.type=='MESH' and (name!='Steering.fbx' or any(obj in items[:1] for items in groups.values())) and not (name=='Cockpit.fbx' and (obj.name=='Bonnet' or obj.name.startswith('Front fender')))]

 bpy.ops.object.select_all(action='DESELECT')
 for o in objects:o.select_set(True)
 bpy.ops.export_scene.fbx(filepath=str(OUT/name),use_selection=True,object_types={'MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False)
export(wheel,'Steering.fbx')
for o in list(bpy.context.selected_objects):bpy.data.objects.remove(o,do_unlink=True)
# Door tops, pillars and windshield upper frame.
for side in [-1,1]:
 cube('Door upper',(side*.865,.65,-.25),(.10,.22,1.30),leather,.035)
 cube('Door silver trim',(side*.803,.70,-.22),(.012,.015,1.10),metal,.005)
 rod('A pillar',(side*.82,.76,.76),(side*.70,1.38,-.18),.034,leather)
 rod('Windshield seal',(side*.84,.77,.79),(side*.72,1.40,-.16),.008,black)
 cube('Mirror housing',(side*1.02,.82,.50),(.25,.115,.11),paint,.045)
 cube('Mirror insert',(side*1.02,.82,.441),(.20,.078,.01),glass,.022)
rod('Roof header',(-.70,1.38,-.18),(.70,1.38,-.18),.032,leather)
cube('Roof lining',(0,1.40,-.88),(1.52,.065,1.40),leather,.025)
cube('Rear view mirror',(.12,1.185,.45),(.245,.065,.035),black,.014)
cube('Rear view reflection',(.12,1.185,.426),(.218,.043,.005),glass,.009)
# Visible sweeping bonnet and fender shoulders.
for side in [-1,1]:
 bpy.ops.mesh.primitive_uv_sphere_add(segments=32,ring_count=16,location=cv((side*.69,.46,1.42)));o=bpy.context.object;o.name='Front fender';o.scale=(.225,.76,.105);o.data.materials.append(paint);smooth(o)
cube('Bonnet',(0,.445,1.39),(1.20,.075,1.40),paint,.09)
# Fine stitched dashboard seam and door hardware.
for i in range(90):
 x=-.77+i*.0172
 rod('Double stitch',(x,.793,.405),(x+.006,.793,.405),.00085,metal)
for side in [-1,1]:
 cube('Door pull recess',(side*.804,.535,-.37),(.025,.095,.29),black,.018)
 rod('Door release',(side*.787,.55,-.48),(side*.787,.55,-.29),.010,metal)
 rod('Mirror stalk',(side*.85,.72,.45),(side*.98,.80,.51),.020,carbon)
 # A slim sill completes the cockpit enclosure.
 cube('Door sill',(side*.84,.36,-.4),(.13,.25,1.65),carbon,.045)
# Enclosed footwell and steering column, visible below the rim.
cube('Footwell carpet',(0,.295,-.29),(1.54,.035,1.96),black,.008)
cube('Driver knee bolster',(-.39,.49,.22),(.65,.19,.21),leather,.06)
rod('Steering column',(-.36,.59,.20),(-.36,.655,-.06),.048,black)
# Recessed passenger display surround and stitched lower console.
cube('Display surround',(.38,.73,.137),(.51,.168,.028),black,.025)
cube('Display glass',(.38,.735,.119),(.445,.116,.009),glass,.012)
for i in range(48):
 z=-.28+i*.010
 rod('Console seam',(.307,.660,z),(.307,.660,z+.004),.0008,metal)
# Small rotary switches and hazard button.
for x in [.26,.42,.58]:
 torus('Climate dial',(x,.565,.155),.024,.006,metal)
 rod('Dial centre',(x,.565,.149),(x,.565,.16),.019,black)
cube('Hazard',(.42,.61,.148),(.028,.022,.014),red,.006)
# Embossed trim slots, dashboard top vent, and restrained metal bezels.
for k in range(17):cube('Demister vent',(-.62+k*.077,.787,.67),(.045,.008,.025),black,.003)
# Black gauge faces are flat, with engraved radial markers.
ink=mat('Instrument ink',(.73,.75,.69),0,.9)
for x,r in [(-.36,.104),(-.59,.071),(-.13,.071)]:
 for i in range(41):
  a=math.radians(-130+i*6.5);rr=r*.84;length=.010 if i%5==0 else .004
  rod('Gauge graduation',(x+math.sin(a)*rr,.80+math.cos(a)*rr,.181),(x+math.sin(a)*(rr-length),.80+math.cos(a)*(rr-length),.181),.00085,ink)
export(list(bpy.context.scene.objects),'Cockpit.fbx')
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'BlenderWork/Cockpit.blend'))
print('COCKPIT_EXPORTED')

