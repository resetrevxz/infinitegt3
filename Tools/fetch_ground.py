import urllib.request,json,pathlib,concurrent.futures
r=pathlib.Path('D:/InfiniteGT3');op=urllib.request.build_opener();op.addheaders=[('User-Agent','Mozilla/5.0')];urllib.request.install_opener(op)
jobs=[]
for n in ['brown_mud_dry','forest_ground_04','gravel_ground_01']:
 d=json.load(urllib.request.urlopen('https://api.polyhaven.com/files/'+n));(r/'AssetDownloads'/f'{n}.files.json').write_text(json.dumps(d));info=json.load(urllib.request.urlopen('https://api.polyhaven.com/info/'+n));(r/'AssetDownloads'/f'{n}.info.json').write_text(json.dumps(info))
 for kind in ['diff','nor_gl','rough']:
  key=kind if kind in d else {'diff':'Diffuse','rough':'Rough'}[kind];e=d[key]['1k'];e=e.get('png',e.get('jpg',e.get('exr')));jobs.append((e['url'],r/'AssetDownloads'/n/(n+'_'+kind+pathlib.Path(e['url']).suffix)))
def fetch(p):
 url,dest=p;dest.parent.mkdir(parents=True,exist_ok=True)
 if not dest.exists():urllib.request.urlretrieve(url,dest)
 print(dest.name,flush=True)
with concurrent.futures.ThreadPoolExecutor(4) as pool:list(pool.map(fetch,jobs))

