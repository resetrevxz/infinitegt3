import pathlib,json,urllib.request,concurrent.futures
r=pathlib.Path('D:/InfiniteGT3');op=urllib.request.build_opener();op.addheaders=[('User-Agent','Mozilla/5.0')];urllib.request.install_opener(op)
jobs=[]
(r/'AssetDownloads').mkdir(parents=True,exist_ok=True)
for n in ['fir_tree_01','tree_small_02','rock_09','rock_moss_set_02','wild_rooibos_bush','grass_medium_01']:
 metadata=r/'AssetDownloads'/f'{n}.files.json'
 if not metadata.exists():metadata.write_text(json.dumps(json.load(urllib.request.urlopen('https://api.polyhaven.com/files/'+n)),indent=2))
 d=json.loads(metadata.read_text());e=d['blend']['1k']['blend'];jobs.append((e['url'],r/'AssetDownloads'/n/(n+'.blend')))
 info=json.load(urllib.request.urlopen('https://api.polyhaven.com/info/'+n));(r/'AssetDownloads'/f'{n}.info.json').write_text(json.dumps(info,indent=2))
 for p,v in e.get('include',{}).items():
  if any(k in p for k in ['_diff_','_nor_gl_','_rough_','_alpha_']):jobs.append((v['url'],r/'AssetDownloads'/n/p))
def fetch(p):
 url,dest=p;dest.parent.mkdir(parents=True,exist_ok=True)
 if not dest.exists():urllib.request.urlretrieve(url,dest)
 print(dest.name,flush=True)
with concurrent.futures.ThreadPoolExecutor(4) as pool:list(pool.map(fetch,jobs))
