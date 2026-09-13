"""Download only declared Poly Haven data; retain checksums and source manifests."""
import json, pathlib, urllib.request, concurrent.futures, hashlib, shutil
ROOT=pathlib.Path(__file__).resolve().parents[1]
opener=urllib.request.build_opener()
opener.addheaders=[('User-Agent','Mozilla/5.0')]
urllib.request.install_opener(opener)
OUT=ROOT/'AssetDownloads'; DEST=ROOT/'InfiniteGT3/Assets/Art/Textures'
DEST.mkdir(parents=True,exist_ok=True)
def get(url):
    return json.load(urllib.request.urlopen(url))
def fetch(item):
    url,path,md5=item; path.parent.mkdir(parents=True,exist_ok=True)
    if not path.exists(): urllib.request.urlretrieve(url,path)
    if md5 and hashlib.md5(path.read_bytes()).hexdigest()!=md5: raise ValueError(str(path))
    print(path.name, path.stat().st_size,flush=True)
    return path
jobs=[]
for name in ['asphalt_02','forest_floor','rock_face','leafy_grass']:
    d=get('https://api.polyhaven.com/files/'+name)
    (OUT/(name+'.files.json')).write_text(json.dumps(d,indent=2))
    info=get('https://api.polyhaven.com/info/'+name)
    (OUT/(name+'.info.json')).write_text(json.dumps(info,indent=2))
    for channel in ['diff','nor_gl','rough','ao']:
        if channel in d:
            entry=d[channel]['2k'].get('jpg',d[channel]['2k'].get('png'))
            if entry: jobs.append((entry['url'],DEST/(name+'_'+channel+pathlib.Path(entry['url']).suffix),entry.get('md5')))
d=get('https://api.polyhaven.com/files/pine_tree_01')
(OUT/'pine_tree_01.info.json').write_text(json.dumps(get('https://api.polyhaven.com/info/pine_tree_01'),indent=2))
entry=d['blend']['1k']['blend']
jobs.append((entry['url'],OUT/'pine_tree_01/pine_tree_01.blend',entry['md5']))
for key,v in entry['include'].items():
    if '_diff_' in key or '_nor_gl_' in key or '_rough_' in key:
        jobs.append((v['url'],OUT/'pine_tree_01'/key,v['md5']))
with concurrent.futures.ThreadPoolExecutor(max_workers=6) as pool: list(pool.map(fetch,jobs))
shutil.copytree(OUT/'pine_tree_01/textures',DEST/'Pine',dirs_exist_ok=True)
print('ASSETS_READY',flush=True)
