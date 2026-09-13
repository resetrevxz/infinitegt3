import json,urllib.request,pathlib,concurrent.futures
opener=urllib.request.build_opener();opener.addheaders=[('User-Agent','Mozilla/5.0')];urllib.request.install_opener(opener)
r=pathlib.Path('D:/InfiniteGT3'); jobs=[]
for name in ['fern_02','rock_moss_set_01']:
 d=json.load(urllib.request.urlopen('https://api.polyhaven.com/files/'+name));(r/'AssetDownloads'/f'{name}.files.json').write_text(json.dumps(d,indent=2))
 info=json.load(urllib.request.urlopen('https://api.polyhaven.com/info/'+name));(r/'AssetDownloads'/f'{name}.info.json').write_text(json.dumps(info,indent=2))
 e=d['blend']['1k']['blend'];print(name,e['size'],flush=True);jobs.append((e['url'],r/'AssetDownloads'/name/(name+'.blend')))
 for p,v in e.get('include',{}).items():
  if any(k in p for k in ['_diff_','_nor_gl_','_rough_','_alpha_']): jobs.append((v['url'],r/'AssetDownloads'/name/p))
def fetch(p):
 url,dest=p;dest.parent.mkdir(parents=True,exist_ok=True)
 if not dest.exists():urllib.request.urlretrieve(url,dest)
 print(dest.name,flush=True)
with concurrent.futures.ThreadPoolExecutor(5) as pool:list(pool.map(fetch,jobs))
