import bpy,pathlib,json
from mathutils import Vector
R=pathlib.Path('D:/InfiniteGT3');bpy.ops.wm.open_mainfile(filepath=str(R/'AssetDownloads/pine_tree_01/pine_tree_01.blend'),load_ui=False,use_scripts=False)
source=bpy.data.objects['pine_tree_01_b_LOD2'];keep=[]
for i,ratio in enumerate([.65,.22,.07]):
 o=source.copy();o.data=source.data.copy();bpy.context.collection.objects.link(o);o.name='Pine_LOD'+str(i);o.hide_set(False);o.hide_viewport=False;o.hide_render=False
 bpy.context.view_layer.objects.active=o;o.select_set(True)
 o.location=(0,0,0);bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
 low=min(v.co.z for v in o.data.vertices)
 for v in o.data.vertices:v.co.z-=low
 mod=o.modifiers.new('Roadside optimization','DECIMATE');mod.ratio=ratio;bpy.ops.object.modifier_apply(modifier=mod.name)
 keep.append(o);print(o.name,len(o.data.polygons),[m.name for m in o.data.materials],flush=True)
bpy.ops.object.select_all(action='DESELECT')
for o in keep:o.select_set(True)
bpy.ops.export_scene.fbx(filepath=str(R/'InfiniteGT3/Assets/Art/Models/Pine.fbx'),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False)
print('PINE_EXPORTED')

