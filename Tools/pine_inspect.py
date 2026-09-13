import bpy,pathlib,json
ROOT=pathlib.Path('D:/InfiniteGT3')
bpy.ops.wm.open_mainfile(filepath=str(ROOT/'AssetDownloads/pine_tree_01/pine_tree_01.blend'),load_ui=False,use_scripts=False)
rows=[]
for o in bpy.data.objects:
 if o.type=='MESH':rows.append({'name':o.name,'verts':len(o.data.vertices),'polys':len(o.data.polygons),'dim':list(o.dimensions),'mods':[(m.name,m.type) for m in o.modifiers]})
(ROOT/'Temp/pine_inspect.json').write_text(json.dumps(rows,indent=2))
print('PINE_INSPECTED',len(rows))
