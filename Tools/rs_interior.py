"""Original 992 GT3 RS-inspired cabin. Blender 5.2, metres, no external assets.

Run from repository root with --background --factory-startup --disable-autoexec.
The Unity car uses its original cameras, mirrors, gauges and WheelColliders.
"""
import bpy, math, pathlib, json
from mathutils import Vector

ROOT=pathlib.Path(__file__).resolve().parents[1]
OUT=ROOT/'InfiniteGT3/Assets/Art/Models'
OUT.mkdir(parents=True,exist_ok=True)
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)

def cv(p): return (p[0],-p[2],p[1])
def material(name,rgb,metal=0,rough=.5):
 m=bpy.data.materials.new(name);m.diffuse_color=(*rgb,1);m.use_nodes=True
 bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*rgb,1)
 bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=rough
 return m
race=material('RS Race-Tex',(.037,.040,.045),0,.88)
leather=material('RS leather',(.064,.065,.068),0,.58)
carbon=material('RS satin carbon',(.045,.052,.060),.42,.38)
weave=material('RS exposed weave',(.10,.12,.135),.3,.42)
black=material('RS shadow polymer',(.009,.012,.016),0,.66)
metal=material('RS titanium',(.33,.35,.37),.84,.32)
silver=material('RS satin silver',(.17,.20,.22),.76,.4)
red=material('RS contrast red',(.62,.019,.013),.1,.42)
thread=material('RS silver thread',(.40,.41,.42),0,.9)
display=material('RS display glass',(.011,.025,.035),.22,.13)
amber=material('RS amber',(.72,.27,.005),0,.3)
rubber=material('RS rubber',(.018,.020,.023),0,.88)

def smooth(o):
 for polygon in o.data.polygons:polygon.use_smooth=True
 return o
def cube(name,p,size,mat,bevel=.008):
 bpy.ops.mesh.primitive_cube_add(size=1,location=cv(p));o=bpy.context.object;o.name=name
 o.scale=(size[0],size[2],size[1]);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 o.data.materials.append(mat)
 if bevel:
  b=o.modifiers.new('Machined radius','BEVEL');b.width=bevel;b.segments=2
  o.modifiers.new('Corner normals','WEIGHTED_NORMAL')
 return o
def rod(name,a,b,r,mat,segments=12):
 a,b=Vector(cv(a)),Vector(cv(b));d=b-a
 bpy.ops.mesh.primitive_cylinder_add(vertices=segments,radius=r,depth=d.length,location=(a+b)/2)
 o=bpy.context.object;o.name=name;o.rotation_euler=d.to_track_quat('Z','Y').to_euler();o.data.materials.append(mat)
 return smooth(o)
def torus(name,p,r,t,mat):
 bpy.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=t,major_segments=48,minor_segments=8,location=cv(p),rotation=(math.pi/2,0,0))
 o=bpy.context.object;o.name=name;o.data.materials.append(mat);return smooth(o)
def shape(name,points,faces,mat,sub=0):
 mesh=bpy.data.meshes.new(name);mesh.from_pydata([cv(p) for p in points],[],faces);mesh.update()
 o=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(o);o.data.materials.append(mat)
 if sub:mod=o.modifiers.new('Tailored curvature','SUBSURF');mod.levels=sub
 return smooth(o)
def badge(name,text,p,size,mat,rotation=(90,0,0)):
 bpy.ops.object.text_add(location=cv(p));o=bpy.context.object;o.name=name;o.data.body=text
 o.data.align_x='CENTER';o.data.size=size;o.data.extrude=.0002;o.data.materials.append(mat)
 o.rotation_euler=[math.radians(v) for v in rotation]
 return o
def stitch(name,a,b,n=20):
 for i in range(n):
  t=i/n;u=min(1,t+.012)
  rod(name,tuple(a[j]*(1-t)+b[j]*t for j in range(3)),tuple(a[j]*(1-u)+b[j]*u for j in range(3)),.0011,thread,6)
def export(path,objects):
 bpy.ops.object.select_all(action='DESELECT')
 for o in objects:
  o.select_set(True);bpy.context.view_layer.objects.active=o
  if o.type=='FONT':bpy.ops.object.convert(target='MESH')
 for o in objects:
  if o.type!='MESH':continue
  bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
  bpy.ops.object.convert(target='MESH')
  bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.cube_project(cube_size=1);bpy.ops.object.mode_set(mode='OBJECT')
 for mat in bpy.data.materials:
  group=[o for o in bpy.context.scene.objects if o.type=='MESH' and len(o.data.materials)==1 and o.data.materials[0]==mat]
  if len(group)<2:continue
  bpy.ops.object.select_all(action='DESELECT')
  for o in group:o.select_set(True)
  bpy.context.view_layer.objects.active=group[0];bpy.ops.object.join();group[0].name=mat.name+' assembly'
 bpy.ops.object.select_all(action='DESELECT')
 for o in bpy.context.scene.objects:
  if o.type=='MESH':o.select_set(True)
 triangles=sum(max(0,len(p.vertices)-2) for o in bpy.context.scene.objects if o.type=='MESH' for p in o.data.polygons)
 bpy.ops.export_scene.fbx(filepath=str(OUT/path),use_selection=True,object_types={'MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False)
 return triangles

# Main dash follows the 992 low horizontal belt, but keeps the three live gauge surfaces free.
profile=[(.54,.67),(.54,.37),(.57,.16),(.69,.11),(.81,.16),(.89,.31),(.90,.44),(.85,.55),(.78,.64)]
verts=[];faces=[]
for i in range(25):
 x=-.83+i*1.66/24
 for y,z in profile:verts.append((x,y-.015*(abs(x)/.83)**2,z))
for i in range(24):
 for j in range(len(profile)-1):
  a=i*len(profile)+j;faces.append((a,a+len(profile),a+len(profile)+1,a+1))
shape('Soft dashboard sweep',verts,faces,race,1)
cube('Dash lower carbon sweep',(0,.615,.26),(1.60,.105,.18),carbon,.03)
cube('Upper dash stitched leather rail',(0,.836,.477),(1.49,.027,.048),leather,.013)
cube('Satin dash reveal',(0,.798,.374),(1.46,.006,.008),silver,.002)
cube('Lower knee panel',(-.39,.48,.14),(.78,.28,.31),leather,.045)
cube('Passenger knee panel',(.45,.49,.18),(.69,.23,.28),leather,.04)
stitch('Dash twin seam',(-.75,.798,.43),(.75,.798,.43),110)
stitch('Knee bolster seam',(-.72,.47,.23),(-.05,.47,.23),58)

# Five-gauge silhouette with the live central trio unobstructed.
for x,r in [(-.36,.107),(-.59,.073),(-.13,.073)]:
 torus('Machined gauge rim',(x,.803,.176),r,.009,metal)
 torus('Inner gauge shadow',(x,.802,.173),r-.010,.003,black)
for x in [-.71,-.01]:
 cube('Outer instrument glass',(x,.80,.176),(.12,.13,.008),display,.03)
 torus('Outer instrument rim',(x,.801,.179),.07,.006,silver)
for x in [-.77,-.74,-.71,-.68,-.65]:
 cube('Instrument bezel fastener',(x,.787,.196),(.004,.004,.002),silver,.001)
for i in range(15):
 x=-.68+i*.093
 cube('Windshield demister',(x,.868,.59),(.052,.004,.021),black,.002)
for x in [.24,.59]:
 cube('Dash lateral vent pocket',(x,.764,.136),(.245,.091,.031),black,.019)
 for k in range(5):cube('Vent blade',(x-.085+k*.042,.765,.119),(.008,.07,.009),silver,.001)

# PCM-ready fixed housing. UI is intentionally authored by the following update.
cube('PCM screen bezel',(.385,.776,.13),(.536,.201,.036),black,.029)
cube('PCM backing glass',(.385,.781,.123),(.493,.157,.008),display,.012)
cube('PCM lower accent',(.385,.689,.108),(.42,.003,.003),silver,.001)
cube('PCM touch ledge',(.385,.682,.105),(.47,.012,.029),leather,.006)
cube('Center vent frame',(.385,.734,.315),(.52,.12,.053),black,.016)
for k in range(7):cube('Center vent blade',(.18+k*.067,.738,.29),(.018,.068,.011),silver,.002)

# Driver-focused rising center tunnel, PDK toggle and physical climate controls.
cube('Tunnel body',(.19,.325,-.32),(.39,.29,1.02),leather,.085)
cube('Tunnel exposed carbon',(.19,.489,-.26),(.33,.018,.75),carbon,.025)
cube('Tunnel raised spine',(.19,.506,-.42),(.086,.014,.42),weave,.008)
cube('Tunnel side rails',(.39,.36,-.27),(.025,.068,.72),silver,.008)
cube('Tunnel side rails',(-.01,.36,-.27),(.025,.068,.72),silver,.008)
cube('PDK selector aperture',(.18,.515,-.115),(.115,.015,.19),black,.018)
cube('PDK compact toggle',(.18,.543,-.112),(.043,.066,.080),silver,.012)
cube('PDK dark grip',(.18,.581,-.116),(.049,.022,.046),black,.007)
for x,label in [(.07,'AUTO'),(.18,'AC'),(.29,'MAX')]:
 torus('Climate machined ring',(x,.606,.388),.027,.006,metal)
 rod('Climate knurled center',(x,.606,.384),(x,.606,.393),.019,black)
 badge('Climate mark',label,(x,.606,.375),.010,thread)
cube('Hazard cap',(.38,.609,.384),(.037,.016,.036),red,.006)
badge('Hazard relief','!',(.38,.609,.372),.019,thread)
for i in range(4):
 x=.12+i*.072
 cube('Console rocker',(x,.512,.025),(.048,.011,.029),black,.006)
 cube('Rocker highlight',(x,.523,.025),(.020,.002,.005),amber,.001)
stitch('Tunnel stitch',(.35,.505,.06),(.35,.505,-.58),62)

# Door cards, pull loops, window controls, pillars, headliner and rear bulkhead.
for side in [-1,1]:
 cube('Door sculpted upper',(side*.85,.72,-.28),(.12,.23,1.43),race,.045)
 cube('Door carbon spear',(side*.773,.675,-.32),(.016,.048,1.01),carbon,.008)
 cube('Door lower soft insert',(side*.80,.46,-.37),(.045,.28,1.15),leather,.03)
 cube('Door pull well',(side*.772,.57,-.28),(.022,.078,.21),black,.013)
 cube('Door pull satin lip',(side*.760,.612,-.28),(.008,.008,.24),silver,.003)
 rod('Red door pull loop',(side*.752,.58,-.36),(side*.752,.59,-.17),.011,red)
 for i in range(6):
  z=-.85+i*.08
  cube('Door speaker perforation',(side*.759,.462,z),(.003,.014,.03),black,.002)
 cube('Window switch',(side*.756,.72,-.12),(.022,.012,.032),silver,.005)
 rod('A pillar', (side*.84,.80,.77),(side*.70,1.38,-.09),.039,race)
 rod('Side roof seal',(side*.73,1.38,-.08),(side*.78,1.38,-1.19),.035,race)
 cube('Door sill exposed weave',(side*.79,.24,-.52),(.17,.055,1.42),weave,.023)
 stitch('Door seam',(side*.77,.665,.21),(side*.77,.665,-.93),57)
cube('Alcantara headliner',(0,1.425,-.62),(1.43,.046,1.28),race,.027)
rod('Windshield top rail',(-.70,1.39,-.09),(.70,1.39,-.09),.041,race)
cube('Rear mirror top bezel',(.12,1.222,.450),(.265,.010,.055),black,.005)
cube('Rear mirror lower bezel',(.12,1.148,.450),(.265,.010,.055),black,.005)
for x in [-.007,.247]:cube('Rear mirror side bezel',(x,1.185,.450),(.010,.075,.055),black,.005)
for side in [-1,1]:
 cube('Door mirror housing',(side*1.02,.82,.51),(.255,.125,.13),carbon,.045)
 rod('Door mirror stalk',(side*.85,.75,.51),(side*.98,.80,.51),.019,carbon)
cube('Rear cabin bulkhead',(0,.70,-1.38),(1.55,.98,.13),black,.07)
cube('Footwell',(-.23,.21,-.53),(1.08,.028,1.38),black,.009)
cube('Passenger footwell',(.48,.21,-.53),(.54,.028,1.38),black,.009)
for x in [-.48,-.34,-.20]:
 cube('Pedal plate',(x,.25,-.01),(.092,.13,.012),metal,.008)
 for k in range(4):cube('Pedal grip',(x,.254,-.05+k*.024),(.075,.003,.006),rubber,.001)
for x in [-.60,-.10]:
 rod('Column control stalk',(x,.685,-.04),(x,.685,-.19),.014,black)
 cube('Stalk fingertip',(x,.685,-.19),(.070,.034,.035),rubber,.012)
torus('Headlight selector bezel',(-.67,.738,.292),.034,.006,metal)
rod('Headlight selector dial',(-.67,.738,.281),(-.67,.738,.260),.022,black,20)

# Deep carbon bucket seats and red six-point harness details, visible when looking aside/back.
for sx in [-.38,.42]:
 cube('Bucket seat shell',(sx,.51,-1.03),(.49,.68,.25),carbon,.085)
 cube('Seat back Race-Tex',(sx,.53,-.86),(.37,.53,.05),race,.043)
 for i in range(4):
  cube('Seat ventilation slot',(sx,.47+i*.085,-.826),(.22,.006,.003),black,.002)
 cube('Shoulder bolster',(sx-.23,.59,-.86),(.10,.40,.10),leather,.039)
 cube('Shoulder bolster',(sx+.23,.59,-.86),(.10,.40,.10),leather,.039)
 cube('Seat base shell',(sx,.30,-.56),(.49,.18,.59),carbon,.07)
 cube('Seat cushion',(sx,.36,-.53),(.39,.09,.48),race,.038)
 cube('Headrest',(sx,.97,-1.05),(.32,.25,.15),race,.06)
 badge('Seat RS mark','RS',(sx,.97,-.963),.045,red)
 for side in [-1,1]:
  rod('Harness shoulder',(sx+side*.09,1.04,-.93),(sx+side*.055,.53,-.79),.022,red)
  rod('Harness lap',(sx+side*.23,.45,-.47),(sx+side*.04,.43,-.72),.021,red)
 cube('Harness buckle',(sx,.45,-.73),(.09,.055,.02),metal,.009)

# Modest Clubsport-style cage behind the seats, without blocking the windshield.
for side in [-1,1]:
 rod('Rear cage hoop',(side*.63,.27,-1.29),(side*.62,1.31,-1.24),.028,red)
 rod('Rear cage brace',(side*.62,1.28,-1.24),(side*.35,.25,-1.55),.023,red)
rod('Rear cage crossbar',(-.63,1.27,-1.24),(.63,1.27,-1.24),.027,red)

interior=list(bpy.context.scene.objects)
interior_triangles=export('RSInterior.fbx',interior)
for o in list(bpy.context.scene.objects):bpy.data.objects.remove(o,do_unlink=True)

# Motorsport steering wheel has four rotary controls, DRS key and PDK paddles.
wheel=[]
wheel.append(torus('Race-Tex steering rim',(0,0,0),.173,.023,race))
for side in [-1,1]:
 wheel.append(cube('Carbon thumb spoke',(side*.099,-.017,-.014),(.13,.042,.05),carbon,.017))
 wheel.append(cube('Thumb grip',(side*.147,.032,-.006),(.053,.084,.058),race,.022))
 wheel.append(cube('PDK paddle',(side*.138,.035,.056),(.036,.156,.016),metal,.011))
 wheel.append(cube('Paddle dark insert',(side*.138,.041,.046),(.024,.112,.005),black,.003))
 for y in [-.065,.052]:
  x=side*.085
  wheel.append(torus('Mode rotary outer',(x,y,-.043),.021,.005,silver))
  wheel.append(rod('Mode rotary knob',(x,y,-.052),(x,y,-.067),.015,black,24))
  wheel.append(cube('Rotary red witness',(x,y+.014,-.070),(.003,.007,.002),red,.001))
  label=({(-1,.052):'MODE',(1,.052):'PASM',(-1,-.065):'DIFF',(1,-.065):'TC/ESC'}[(side,y)])
  mark=badge('Rotary label',label,(x,y-.031,-.071),.011,thread);mark.scale.x=-1;wheel.append(mark)
 for y in [-.024,.009]:wheel.append(cube('Multifunction key',(side*.064,y,-.058),(.021,.018,.008),black,.004))
wheel.append(cube('Steering central airbag',(0,-.014,-.027),(.124,.105,.065),race,.031))
wheel.append(cube('Steering center crest',(0,-.012,-.065),(.047,.061,.005),metal,.01))
wheel.append(cube('Center top red stripe',(0,.171,-.008),(.015,.042,.052),red,.003))
wheel.append(cube('DRS key',(0,-.115,-.059),(.045,.027,.016),red,.007))
mark=badge('DRS legend','DRS',(0,-.115,-.072),.015,thread);mark.scale.x=-1;wheel.append(mark)
steering_triangles=export('RSSteering.fbx',wheel)
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'ArtSource/RSInterior.blend'))
report={'interiorPartsBeforeBatch':len(interior),'steeringPartsBeforeBatch':len(wheel),'interiorTriangles':interior_triangles,'steeringTriangles':steering_triangles,'blender':bpy.app.version_string,'source':'Original procedural geometry','references':'Porsche Newsroom 992 GT3 RS press material (visual reference only)'}
(ROOT/'Review/rs-interior-model.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('RS_INTERIOR_EXPORTED',report)
