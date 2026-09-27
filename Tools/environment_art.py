import bpy,pathlib,json,numpy as np
from mathutils import Vector
R=pathlib.Path('D:/InfiniteGT3');OUT=R/'InfiniteGT3/Assets/Art/Environment';OUT.mkdir(parents=True,exist_ok=True)
manifest={'license':'CC0 https://polyhaven.com/license','models':[],'materials':[]}
assets={
 'fir_tree_01':[('Fir','fir_tree_01_c_LOD2',1,[.40,.12,.035])],
 'tree_small_02':[('Broadleaf','tree_small_02_LOD1',1.45,[.026,.008,.002])],
 'rock_09':[('Granite','rock_09_LOD2',15,[.7,.22])],
 'rock_moss_set_02':[(f'MossBoulder{v}',f'rock_moss_set_02_rock{n}',1,[.22,.06]) for v,n in [('A','07'),('B','10'),('C','11')]],
 'wild_rooibos_bush':[('Shrub','wild_rooibos_bush_a_LOD3',1.6,[.45,.12])],
 'grass_medium_01':[('GrassShort','grass_medium_01_mid_b_LOD2',1.7,[1]),('GrassTall','grass_medium_01_tall_a_LOD1',2.3,[1])]}
def pixels(p,linear=False):
 im=bpy.data.images.load(str(p),check_existing=False)
 if linear:im.colorspace_settings.name='Non-Color'
 a=np.array(im.pixels[:],dtype=np.float32).reshape(im.size[1],im.size[0],4);bpy.data.images.remove(im);return a
def save(name,a,linear=False):
 h,w,_=a.shape;im=bpy.data.images.new(name,width=w,height=h,alpha=True)
 if linear:im.colorspace_settings.name='Non-Color'
 im.pixels.foreach_set(a.astype(np.float32).ravel());im.filepath_raw=str(OUT/(name+'.png'));im.file_format='PNG';im.save();bpy.data.images.remove(im)
for asset,models in assets.items():
 bpy.ops.wm.open_mainfile(filepath=str(R/'AssetDownloads'/asset/(asset+'.blend')),load_ui=False,use_scripts=False)
 src=R/'AssetDownloads'/asset/'textures'
 for diffuse in src.glob('*_diff_*'):
  base=diffuse.name.split('_diff_')[0];a=pixels(diffuse);alpha=list(src.glob(base+'_alpha_*'))
  if alpha:a[:,:,3]=pixels(alpha[0],True)[:,:,0]
  save(base+'_color',a)
  normal=list(src.glob(base+'_nor_gl_*'))
  if normal:save(base+'_normal',pixels(normal[0],True),True)
  rough=list(src.glob(base+'_rough_*'))
  if rough:
   mask=pixels(rough[0],True);mask[:,:,3]=1-mask[:,:,0];mask[:,:,0]=0;mask[:,:,1:3]=1;save(base+'_mask',mask,True)
  manifest['materials'].append({'name':base,'alpha':bool(alpha),'normal':bool(normal),'mask':bool(rough),'source':asset})
 for name,source,scale,ratios in models:
  original=bpy.data.objects[source];keep=[];stats=[]
  for lod,ratio in enumerate(ratios):
   bpy.ops.object.select_all(action='DESELECT');o=original.copy();o.data=original.data.copy();bpy.context.collection.objects.link(o);o.name=name+'_LOD'+str(lod);o.hide_set(False);o.hide_viewport=False;o.hide_render=False;o.select_set(True);bpy.context.view_layer.objects.active=o;o.location=(0,0,0);bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
   lo=Vector((min(v.co.x for v in o.data.vertices),min(v.co.y for v in o.data.vertices),min(v.co.z for v in o.data.vertices)));hi=Vector((max(v.co.x for v in o.data.vertices),max(v.co.y for v in o.data.vertices),max(v.co.z for v in o.data.vertices)));center=Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z))
   for v in o.data.vertices:v.co=(v.co-center)*scale
   if ratio<1:
    m=o.modifiers.new('Roadside LOD','DECIMATE');m.ratio=ratio;bpy.ops.object.modifier_apply(modifier=m.name)
   keep.append(o);o.data.calc_loop_triangles();stats.append(len(o.data.loop_triangles))
  bpy.ops.object.select_all(action='DESELECT')
  for o in keep:o.select_set(True)
  bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False)
  manifest['models'].append({'name':name,'source':asset,'object':source,'triangles':stats,'materials':[m.name for m in keep[0].data.materials]});print(name,stats,flush=True)
(R/'Review/environment-assets.json').write_text(json.dumps(manifest,indent=2))
print('ENVIRONMENT_ART_EXPORTED',flush=True)
