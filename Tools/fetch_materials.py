import pathlib,json,urllib.request,concurrent.futures
opener=urllib.request.build_opener();opener.addheaders=[('User-Agent','Mozilla/5.0')];urllib.request.install_opener(opener)
root=pathlib.Path('D:/InfiniteGT3')
jobs=[]
for n in ['asphalt_02','forest_floor','rock_face','leafy_grass']:
 d=json.load(open(root/'AssetDownloads'/f'{n}.files.json'))
 for k,c in [('Diffuse','diff'),('Rough','rough'),('AO','ao')]:
  if k in d:
   e=d[k]['2k'].get('jpg',d[k]['2k'].get('png'));jobs.append((e['url'],root/'InfiniteGT3/Assets/Art/Textures'/f'{n}_{c}.jpg'))
with concurrent.futures.ThreadPoolExecutor(6) as pool:list(pool.map(lambda p:urllib.request.urlretrieve(*p),jobs))
print('TEXTURES_COMPLETE')
