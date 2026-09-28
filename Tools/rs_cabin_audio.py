"""Generate original dry cockpit switch and assistance cues; no sampled assets."""
import math, pathlib, random, struct, wave

OUT=pathlib.Path(__file__).resolve().parents[1]/'InfiniteGT3/Assets/Art/Audio'
OUT.mkdir(parents=True,exist_ok=True)
RATE=44100
def write(name,duration,voice):
 rng=random.Random(992)
 frames=[]
 for i in range(int(RATE*duration)):
  t=i/RATE
  value=max(-1,min(1,voice(t,rng)))
  frames.append(struct.pack('<h',round(value*32767)))
 with wave.open(str(OUT/name),'wb') as wav:
  wav.setnchannels(1);wav.setsampwidth(2);wav.setframerate(RATE);wav.writeframes(b''.join(frames))

def tick(t,rng):
 first=(rng.random()*2-1)*math.exp(-t*180)*.38
 return first+(rng.random()*2-1)*math.exp(-max(0,t-.045)*150)*.20*(t>.045)
def button(t,rng):
 return ((rng.random()*2-1)*math.exp(-t*85)*.17 + math.sin(2*math.pi*430*t)*math.exp(-t*90)*.12)
def assist(t,rng):
 envelope=min(1,t*120)*math.exp(-t*14)
 return math.sin(2*math.pi*(1180*t+95*t*t))*envelope*.13

write('rs_indicator_tick.wav',.12,tick)
write('rs_control_click.wav',.10,button)
write('rs_assist_chirp.wav',.18,assist)
print('RS_CABIN_AUDIO_EXPORTED')
