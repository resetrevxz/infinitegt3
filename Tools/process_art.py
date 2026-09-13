import bpy,pathlib,shutil,numpy as np,math
from mathutils import Vector
R=pathlib.Path('D:/InfiniteGT3');T=R/'InfiniteGT3/Assets/Art/Textures';M=R/'InfiniteGT3/Assets/Art/Models'
def save_pixels(name,a):
 h,w,_=a.shape;im=bpy.data.images.new(name,width=w,height=h,alpha=True);im.colorspace_settings.name='Non-Color';im.pixels.foreach_set(a.astype(np.float32).ravel());im.filepath_raw=str(T/(name+'.png'));im.file_format='PNG';im.save();bpy.data.images.remove(im)
def load(path,noncolor=False):
 im=bpy.data.images.load(str(path),check_existing=False)
 if noncolor:im.colorspace_settings.name='Non-Color'
 a=np.array(im.pixels[:],dtype=np.float32).reshape(im.size[1],im.size[0],4);bpy.data.images.remove(im);return a
for n in ['asphalt_02','forest_floor','rock_face','leafy_grass']:
 rough=load(T/(n+'_rough.jpg'),True);ao=load(T/(n+'_ao.jpg'),True) if (T/(n+'_ao.jpg')).exists() else rough*0+1
 mask=rough.copy();mask[:,:,0]=0;mask[:,:,1]=ao[:,:,0];mask[:,:,2]=1;mask[:,:,3]=1-rough[:,:,0];save_pixels(n+'_mask',mask)
# Original tileable microtexture: alternating woven carbon bundles, never an external image.
n=512;y,x=np.mgrid[:n,:n];stripe=((x//16+y//16)%2);weave=np.where(stripe==0,.5+.5*np.sin(y*np.pi/3),.5+.5*np.sin(x*np.pi/3));shade=.18+.11*weave+.07*np.where(stripe==0,np.sin(x*np.pi/16)**2,np.sin(y*np.pi/16)**2)
a=np.ones((n,n,4));a[:,:,:3]=shade[:,:,None];save_pixels('carbon_weave',a)
rng=np.random.default_rng(84);noise=rng.random((n,n))*.11+.29;a[:,:,:3]=noise[:,:,None];save_pixels('alcantara_grain',a)
# Import source data without executing embedded code; export one normalized prop per type.
for asset,out in [('fern_02','Fern'),('rock_moss_set_01','MossRock')]:
 bpy.ops.wm.open_mainfile(filepath=str(R/'AssetDownloads'/asset/(asset+'.blend')),load_ui=False,use_scripts=False)
 meshes=[o for o in bpy.data.objects if o.type=='MESH'];print(asset,[(o.name,len(o.data.polygons)) for o in meshes],flush=True)
 meshes.sort(key=lambda o:o.name);o=next((o for o in meshes if 'LOD0' in o.name),meshes[0]);bpy.ops.object.select_all(action='DESELECT');o.hide_set(False);o.hide_viewport=False;o.hide_render=False;o.select_set(True);bpy.context.view_layer.objects.active=o
 bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
 low=Vector((min(v.co.x for v in o.data.vertices),min(v.co.y for v in o.data.vertices),min(v.co.z for v in o.data.vertices)));high=Vector((max(v.co.x for v in o.data.vertices),max(v.co.y for v in o.data.vertices),max(v.co.z for v in o.data.vertices)));center=Vector(((low.x+high.x)/2,(low.y+high.y)/2,low.z))
 for v in o.data.vertices:v.co-=center
 o.name=out
 bpy.ops.export_scene.fbx(filepath=str(M/(out+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False)
 src=R/'AssetDownloads'/asset/'textures'
 for p in src.glob('*'):
  if '_diff_' in p.name:
   im=bpy.data.images.load(str(p),check_existing=False)
   if out=='Fern':
    alpha=next(src.glob('*_alpha_*'));a=bpy.data.images.load(str(alpha),check_existing=False);a.colorspace_settings.name='Non-Color';pixels=np.array(im.pixels[:]).reshape(-1,4);mask=np.array(a.pixels[:]).reshape(-1,4);pixels[:,3]=mask[:,0];im.pixels.foreach_set(pixels.astype(np.float32).ravel())
   im.pixels[0];im.filepath_raw=str(T/(out+'_diff.png'));im.file_format='PNG';im.save()
  if '_nor_gl_' in p.name:
   im=bpy.data.images.load(str(p),check_existing=False);im.colorspace_settings.name='Non-Color';im.pixels[0];im.filepath_raw=str(T/(out+'_normal.png'));im.file_format='PNG';im.save()
print('ART_PROCESSED')


