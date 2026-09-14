# Original GT-inspired body and forged wheels. No branded or third-party car geometry.
import bpy,math,pathlib
from mathutils import Vector
R=pathlib.Path('D:/InfiniteGT3');OUT=R/'InfiniteGT3/Assets/Art/Models'
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
def cv(p):return (p[0],-p[2],p[1])
def mat(n,c,metal=0,rough=.4):
 m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);m.use_nodes=True;b=m.node_tree.nodes.get('Principled BSDF');b.inputs['Base Color'].default_value=(*c,1);b.inputs['Metallic'].default_value=metal;b.inputs['Roughness'].default_value=rough;return m
paint=mat('GT silver',(.38,.42,.45),.85,.22);carbon=mat('Carbon',(.035,.04,.045),.5,.4);black=mat('Black polymer',(.01,.012,.014));rim=mat('Forged bronze',(.23,.18,.11),.8,.28);rubber=mat('Tyre rubber',(.012,.012,.013),0,.83);lamp=mat('Headlamp glass',(.56,.68,.74),.3,.18);red=mat('Tail lamp',(.5,.012,.006),.3,.2)
def mesh(n,v,f,m):
 me=bpy.data.meshes.new(n);me.from_pydata([cv(p) for p in v],[],f);me.update();o=bpy.data.objects.new(n,me);bpy.context.collection.objects.link(o);o.data.materials.append(m)
 for p in me.polygons:p.use_smooth=True
 bpy.context.view_layer.objects.active=o;o.select_set(True);bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT');o.select_set(False);return o

def cube(n,p,s,m,b=.01):
 bpy.ops.mesh.primitive_cube_add(size=1,location=cv(p));o=bpy.context.object;o.name=n;o.scale=(s[0],s[2],s[1]);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(m)
 if b:mod=o.modifiers.new('Soft manufacturing edge','BEVEL');mod.width=b;mod.segments=3;o.modifiers.new('Weighted normals','WEIGHTED_NORMAL')
 return o
def rod(n,a,b,r,m):
 a=Vector(cv(a));b=Vector(cv(b));bpy.ops.mesh.primitive_cylinder_add(vertices=16,radius=r,depth=(b-a).length,location=(a+b)/2);o=bpy.context.object;o.name=n;o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler();o.data.materials.append(m)
 for p in o.data.polygons:p.use_smooth=len(p.vertices)==4
 return o
# Continuous body shell using refined longitudinal sections and a rounded shoulder profile.
sections=[(-2.20,.72,.57),(-2.07,.86,.69),(-1.72,.93,.78),(-1.10,.95,.79),(-.65,.91,.68),(0,.88,.64),(.65,.89,.62),(1.2,.95,.67),(1.65,.94,.62),(2.12,.85,.49),(2.372,.69,.37)]
profile=[(0,1),(.45,.985),(.80,.95),(.965,.82),(1,.55),(.995,.19),(.85,0),(-.85,0),(-.995,.19),(-1,.55),(-.965,.82),(-.80,.95),(-.45,.985)]
v=[];f=[]
for z,w,h in sections:
 for px,py in profile:v.append((px*w,.19+py*(h-.19),z))
N=len(profile)
for i in range(len(sections)-1):
 for j in range(N):a=i*N+j;b=i*N+(j+1)%N;f.append((a,b,b+N,a+N))
f.append(tuple(range(N-1,-1,-1)));f.append(tuple((len(sections)-1)*N+j for j in range(N)))
body=mesh('Sculpted GT body',v,f,paint);bpy.context.view_layer.objects.active=body;sub=body.modifiers.new('Coachwork surface','SUBSURF');sub.levels=2;bpy.ops.object.modifier_apply(modifier=sub.name)
# Open wheel arches cut through the body, then softened.
for z in [1.38,-1.077]:
 bpy.ops.mesh.primitive_cylinder_add(vertices=64,radius=.405,depth=2.5,location=cv((0,.355,z)),rotation=(0,math.pi/2,0));cut=bpy.context.object;bpy.context.view_layer.objects.active=body;mod=body.modifiers.new('Wheel arch','BOOLEAN');mod.operation='DIFFERENCE';mod.solver='EXACT';mod.object=cut;bpy.ops.object.modifier_apply(modifier=mod.name);bpy.data.objects.remove(cut,do_unlink=True)
# The passenger cell is open above the floor. A closed body loft otherwise cuts through
# the steering wheel and console when seen from the driver's seat.
bpy.ops.mesh.primitive_cube_add(size=1,location=cv((0,1.0,-.28)))
cut=bpy.context.object;cut.scale=(1.55,2.10,1.44)
bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
bpy.context.view_layer.objects.active=body
mod=body.modifiers.new('Passenger cell opening','BOOLEAN');mod.operation='DIFFERENCE';mod.solver='EXACT';mod.object=cut
bpy.ops.object.modifier_apply(modifier=mod.name);bpy.data.objects.remove(cut,do_unlink=True)
bevel=body.modifiers.new('Panel radii','BEVEL');bevel.width=.009;bevel.segments=2;body.modifiers.new('Surface normals','WEIGHTED_NORMAL')
# Thin splitter, side skirts, cooling slots and rear aero.
cube('Front splitter',(0,.175,2.08),(1.79,.045,.49),carbon,.035)
for s in [-1,1]:
 cube('Side skirt',(s*.88,.20,.03),(.09,.10,1.65),carbon,.022)
 cube('Front inlet',(s*.49,.31,2.20),(.39,.13,.045),black,.026)
 for j in range(4):cube('Intake vane',(s*.49,.275+j*.026,2.227),(.32,.008,.016),carbon,.002)
 # Low oval lamps follow the fender slope.
 bpy.ops.mesh.primitive_uv_sphere_add(segments=32,ring_count=16,location=cv((s*.66,.50,1.95)));o=bpy.context.object;o.name='Headlamp';o.scale=(.155,.17,.046);o.data.materials.append(lamp)
 for p in o.data.polygons:p.use_smooth=True
 cube('Aero wing upright',(s*.56,.90,-1.76),(.035,.42,.16),carbon,.014)
 cube('Wing endplate',(s*.95,1.12,-1.80),(.025,.20,.43),carbon,.016)
 rod('Rear exhaust',(s*.21,.22,-2.23),(s*.21,.22,-2.31),.047,black)
 cube('Door handle',(s*.901,.69,-.66),(.018,.025,.13),carbon,.008)
 cube('Tail light',(s*.45,.61,-2.18),(.73,.035,.03),red,.013)
cube('Rear wing',(0,1.16,-1.82),(1.92,.043,.40),carbon,.04)
cube('Rear diffuser',(0,.19,-2.08),(1.63,.06,.48),carbon,.028)
for x in [-.65,-.36,0,.36,.65]:cube('Diffuser vane',(x,.145,-2.14),(.018,.13,.39),carbon,.006)
# Carbon bonnet extraction louvers.
for s in [-1,1]:
 for j in range(5):cube('Bonnet louver',(s*.36,.621-j*.003,1.30+j*.052),(.24,.016,.022),carbon,.004)
def export(name,objects):
 # Merge by material to preserve the authored shape without hundreds of draw calls.
 groups={}
 for obj in list(objects):
  if obj.type!='MESH':continue
  if name=='Cockpit.fbx' and (obj.name=='Bonnet' or obj.name.startswith('Front fender')):
   objects.remove(obj);continue
  if name=='Cockpit.fbx' and obj.name.startswith(('Rear view reflection','Mirror insert')):continue
  bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
  bpy.ops.object.convert(target='MESH')
  key=obj.data.materials[0].name if len(obj.data.materials)==1 else obj.name
  groups.setdefault(key,[]).append(obj)
 for key,items in groups.items():
  if len(items)<2:continue
  bpy.ops.object.select_all(action='DESELECT')
  for obj in items:obj.select_set(True)
  bpy.context.view_layer.objects.active=items[0];bpy.ops.object.join();items[0].name=key+' assembly'
 objects=[obj for obj in bpy.context.scene.objects if obj.type=='MESH' and not (name=='Cockpit.fbx' and (obj.name=='Bonnet' or obj.name.startswith('Front fender')))]

 bpy.ops.object.select_all(action='DESELECT')
 for o in objects:o.select_set(True)
 bpy.ops.export_scene.fbx(filepath=str(OUT/name),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False)
export('GTBody.fbx',list(bpy.context.scene.objects));bpy.ops.wm.save_as_mainfile(filepath=str(R/'BlenderWork/GTBody.blend'))
bpy.ops.object.select_all(action='SELECT');bpy.ops.object.delete(use_global=False)
# Radial tyre surface, cast rim lip, and twenty forged spokes.
v=[];f=[];rows=[(-.148,.25),(-.157,.305),(-.145,.344),(-.115,.356),(.115,.356),(.145,.344),(.157,.305),(.148,.25)]
for x,r in rows:
 for j in range(96):a=j*math.tau/96;v.append((x,math.cos(a)*r,math.sin(a)*r))
for i in range(len(rows)-1):
 for j in range(96):a=i*96+j;b=i*96+(j+1)%96;f.append((a,b,b+96,a+96))
mesh('Performance tyre',v,f,rubber)
for side in [-1,1]:
 x=side*.153
 for rr in [.246,.263]:
  for j in range(64):a=j*math.tau/64;b=(j+1)*math.tau/64;rod('Rim lip',(x,math.cos(a)*rr,math.sin(a)*rr),(x,math.cos(b)*rr,math.sin(b)*rr),.007,rim)
 for j in range(10):
  a=j*math.tau/10
  for offset in [-.07,.07]:rod('Forged spoke',(x,math.cos(a)*.056,math.sin(a)*.056),(x,math.cos(a+offset)*.24,math.sin(a+offset)*.24),.007,rim)
 rod('Centre lock',(x,0,0),(x+side*.016,0,0),.042,black)
 for j in range(5):a=j*math.tau/5;rod('Hub bolt',(x,math.cos(a)*.028,math.sin(a)*.028),(x+side*.017,math.cos(a)*.028,math.sin(a)*.028),.005,rim)
# Shallow circumferential tread channels in the texture silhouette.
for xx in [-.078,-.026,.026,.078]:
 for j in range(64):a=j*math.tau/64;b=(j+1)*math.tau/64;rod('Tread groove',(xx,.356*math.cos(a),.356*math.sin(a)),(xx,.356*math.cos(b),.356*math.sin(b)),.0017,black)
export('GTWheel.fbx',list(bpy.context.scene.objects));print('GT_BODY_AND_WHEELS_EXPORTED')

