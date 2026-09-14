"""Build the game's audio bank from documented recordings and original mechanical layers.
Offline authoring only: numpy, scipy and soundfile. Runtime has no Python dependency.
"""
from pathlib import Path
import sys,json
sys.path.insert(0,str(Path('Temp/audio-deps').resolve()))
import numpy as np
import soundfile as sf
from scipy import signal
ROOT=Path(__file__).resolve().parents[1]
SRC=ROOT/'AssetDownloads/Audio';OUT=ROOT/'InfiniteGT3/Assets/Art/Audio';OUT.mkdir(parents=True,exist_ok=True)
RATE=48000;rng=np.random.default_rng(79241);report=[]
def read(name):
 x,rate=sf.read(SRC/name,always_2d=True)
 if rate!=RATE:x=signal.resample_poly(x,RATE,rate,axis=0)
 return x

def normalize(x,rms=.16):
 x=x-np.mean(x,axis=0);x=x*(rms/max(1e-8,np.sqrt(np.mean(x*x))))
 return x*min(1,.88/max(1e-8,np.max(np.abs(x))))

def loop(x,seconds=.06):
 n=min(int(seconds*RATE),len(x)//4);a=np.linspace(0,1,n)[:,None] if x.ndim==2 else np.linspace(0,1,n)
 y=x[:-n].copy();y[:n]=x[-n:]*(1-a)+x[:n]*a
 return y

def save(name,x,rms=.16):
 x=normalize(x,rms);sf.write(OUT/(name+'.wav'),x,RATE,subtype='PCM_16')
 report.append(dict(name=name,seconds=round(len(x)/RATE,3),peak=float(np.max(np.abs(x))),rms=float(np.sqrt(np.mean(x*x)))))

def noise(seconds,low,high,stereo=False):
 n=int(seconds*RATE);x=rng.normal(size=(n,2) if stereo else n)
 f=np.fft.rfftfreq(n,1/RATE);shape=np.minimum(1,(f/max(low,1))**2)/(1+(f/high)**3);shape[0]=0
 return np.fft.irfft(np.fft.rfft(x,axis=0)*shape[:,None] if stereo else np.fft.rfft(x)*shape,n=n,axis=0)

rev=read('car-rev-beetlemuse.mp3').mean(axis=1)
# Distinct portions of the original rev provide changing broadband timbre. The firing
# pulse layer is authored for a six-cylinder four-stroke cadence, not claimed recorded RPM.
bands=[1000,2000,3400,5000,6800,8700];regions=[(4.2,5.5),(3.45,4.15),(.50,1.20),(1.10,1.90),(2.0,2.75),(2.5,3.20)]
for i,(rpm,(start,end)) in enumerate(zip(bands,regions)):
 part=rev[int(start*RATE):int(end*RATE)]
 part=signal.sosfiltfilt(signal.butter(2,[75,6500],btype='bandpass',fs=RATE,output='sos'),part)
 part=loop(part);texture=np.resize(part,RATE*2);texture=normalize(texture,.14)
 t=np.arange(RATE*2)/RATE;phase=2*np.pi*(rpm/20)*t
 pulse=sum(np.sin(phase*h+.17*h)/(h**1.05) for h in range(1,12));pulse=normalize(pulse,.12)
 load=np.tanh((texture*.9+pulse*.75)*(1.1+i*.14))
 coast=signal.sosfiltfilt(signal.butter(2,1800+i*330,fs=RATE,output='sos'),texture*.65+pulse*.5)
 save('engine_load_'+str(rpm),loop(load,.04),.20)
 save('engine_coast_'+str(rpm),loop(coast,.04),.13)
save('intake',noise(6,350,5200),.12)
save('wind',noise(10,55,1600,True),.16)
save('road_roll',noise(8,60,1100,True),.17)
save('gravel',noise(6,200,8000,True)*(1+.65*np.sin(2*np.pi*31*np.arange(6*RATE)/RATE)[:,None]),.18)
rain=read('rain-owlstorm.mp3');save('rain_cabin',loop(rain[8*RATE:32*RATE],.6),.19)
scrub=read('tire-scrub-tom-haigh.wav').mean(axis=1);save('tire_scrub',loop(signal.sosfiltfilt(signal.butter(2,4200,fs=RATE,output='sos'),scrub)),.18)
for name,duration,frequency,decay in [('shift',.16,135,32),('suspension',.20,73,24),('impact',.55,52,11)]:
 t=np.arange(int(duration*RATE))/RATE;body=np.sin(2*np.pi*frequency*t)*np.exp(-t*decay);grain=rng.normal(size=len(t))*np.exp(-t*decay*1.5)*.4
 envelope=np.minimum(1,t/.002)*np.minimum(1,(duration-t)/.012)
 save(name,(body+grain)*envelope,.18)
(OUT/'bank-report.json').write_text(json.dumps(report,indent=2))
print(json.dumps({'clips':len(report),'seconds':sum(r['seconds'] for r in report),'max_peak':max(r['peak'] for r in report)}))
