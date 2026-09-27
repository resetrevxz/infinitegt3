import bpy,pathlib,numpy as np,json,wave
R=pathlib.Path('D:/InfiniteGT3');OUT=R/'InfiniteGT3/Assets/Art/Environment'
def read(p):
 im=bpy.data.images.load(str(p),check_existing=False);a=np.array(im.pixels[:],dtype=np.float32).reshape(im.size[1],im.size[0],4);bpy.data.images.remove(im);return a
def save(n,a):
 h,w,_=a.shape;im=bpy.data.images.new(n,width=w,height=h,alpha=True);im.pixels.foreach_set(a.astype(np.float32).ravel());im.filepath_raw=str(OUT/(n+'.png'));im.file_format='PNG';im.save();bpy.data.images.remove(im)
for name,source in [('Soil',R/'AssetDownloads/brown_mud_dry/brown_mud_dry_diff.jpg'),('Moss',R/'AssetDownloads/forest_ground_04/forest_ground_04_diff.jpg'),('Gravel',R/'AssetDownloads/gravel_ground_01/gravel_ground_01_diff.jpg'),('Litter',R/'InfiniteGT3/Assets/Art/Textures/forest_floor_diff.jpg'),('DeadGrass',R/'InfiniteGT3/Assets/Art/Textures/leafy_grass_diff.jpg')]:
 if not source.exists():source=next(source.parent.glob(source.stem+'.*'))
 a=read(source);h,w,_=a.shape;y,x=np.mgrid[:h,:w];u=(x+.5)/w*2-1;v=(y+.5)/h*2-1;r=np.sqrt(u*u+v*v);rng=np.random.default_rng(71);a[:,:,3]=np.clip((1-r)*7+rng.random((h,w))*.38,0,1);save(name+'_patch',a)
n=512;y,x=np.mgrid[:n,:n];u=x/n;v=y/n
# Seamless fractal roughness: avoid the old periodic sine lattice in wet highlights.
rng=np.random.default_rng(241);fy,fx=np.meshgrid(np.fft.fftfreq(n)*n,np.fft.fftfreq(n)*n,indexing='ij')
spectrum=np.fft.fft2(rng.standard_normal((n,n)))/(1+fx*fx+fy*fy)**.83
field=np.fft.ifft2(spectrum).real;lo,hi=np.percentile(field,[3,97]);f=np.clip((field-lo)/(hi-lo),0,1)
mask=np.ones((n,n,4));mask[:,:,0]=0;mask[:,:,3]=.32+f*.38;save('WetRoad_mask',mask)
normal=np.ones((n,n,4));normal[:,:,0]=.5+np.sin(x*.38+np.sin(y*.19))*.035;normal[:,:,1]=.5+np.cos(y*.4+np.cos(x*.21))*.035;normal[:,:,2]=1;save('Water_normal',normal)
a=np.ones((n,n,4));a[:,:,3]=np.clip((1-np.sqrt((u*2-1)**2+(v*2-1)**2))*5,0,1);save('Water_edge',a)
# Original broadband rumble, filtered noise and staggered low booms. No downloaded audio code.
sr=22050;t=np.arange(sr*5)/sr;rng=np.random.default_rng(92);noise=rng.standard_normal(t.size);low=np.convolve(noise,np.ones(95)/95,mode='same');env=(1-np.exp(-t*35))*np.exp(-t*.8);signal=low*env
for delay in [0,.28,.75,1.2]:
 d=np.maximum(0,t-delay);signal+=.13*np.sin(2*np.pi*(36*d-1.5*d*d))*np.exp(-d*2.5)*(t>=delay)
signal=signal/max(abs(signal))*.75
with wave.open(str(OUT/'Thunder.wav'),'wb') as w:w.setnchannels(1);w.setsampwidth(2);w.setframerate(sr);w.writeframes((signal*32767).astype('<i2').tobytes())
print('GROUND_AND_THUNDER_READY')
