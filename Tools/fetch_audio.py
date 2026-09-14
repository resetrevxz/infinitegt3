"""Fetch documented audio data. Downloaded code is never executed."""
from pathlib import Path
import urllib.request,hashlib,json
root=Path(__file__).resolve().parents[1];folder=root/'AssetDownloads/Audio';folder.mkdir(parents=True,exist_ok=True)
sources=[('car-rev-beetlemuse.mp3','https://cdn.freesound.org/previews/678/678961_10334845-hq.mp3','https://freesound.org/people/Beetlemuse/sounds/678961/','CC0-1.0'),('rain-owlstorm.mp3','https://cdn.freesound.org/previews/541/541291_140737-hq.mp3','https://freesound.org/people/OwlStorm/sounds/541291/','CC0-1.0'),('tire-scrub-tom-haigh.wav','https://opengameart.org/sites/default/files/tires_squal_loop.wav','https://opengameart.org/content/car-tire-squeal-skid-loop','CC-BY-3.0')]
manifest=[]
for name,url,source,license in sources:
 path=folder/name
 if not path.exists():
  request=urllib.request.Request(url,headers={'User-Agent':'Mozilla/5.0'})
  with urllib.request.urlopen(request,timeout=60) as response:path.write_bytes(response.read())
 manifest.append(dict(file=name,url=url,source=source,license=license,sha256=hashlib.sha256(path.read_bytes()).hexdigest()))
(root/'Tools/audio-sources.json').write_text(json.dumps(manifest,indent=2)+'\n')
print('Verified',len(manifest),'audio sources')
