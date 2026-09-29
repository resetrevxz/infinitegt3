using UnityEngine;
namespace InfiniteGT {
// One bounded voice bank for the cockpit. Physics supplies the state; audio never drives physics.
public class GTAudio:MonoBehaviour {
 public GTCar car;
 public GTSession session;
 public GTAudioBank bank;
 public float EngineLevel {get;private set;}
 public float WindLevel {get;private set;}
 public float ScrubLevel {get;private set;}
 public float OffroadLevel {get;private set;}
 public int ShiftSounds {get;private set;}
 public int ImpactSounds {get;private set;}
 AudioSource[] load,coast;
 AudioSource intake,wind,rolling,scrub,gravel,rain,mechanical;
 AudioLowPassFilter engineFilter,cabinFilter;
 AudioEchoFilter tunnelEcho;
 float engineLoad,offroad,impactCooldown,suspensionCooldown,previousVerticalSpeed;
 int previousGear;
 bool ready;
 void Start(){
  if(!bank||bank.rpm.Length<2||bank.load.Length!=bank.rpm.Length||bank.coast.Length!=bank.rpm.Length){Debug.LogError("Infinite GT audio bank is missing or inconsistent.",this);enabled=false;return;}
  var engineRoot=new GameObject("Engine sound layers");engineRoot.transform.SetParent(transform,false);
  load=new AudioSource[bank.rpm.Length];coast=new AudioSource[bank.rpm.Length];
  for(int i=0;i<load.Length;i++){load[i]=Loop(engineRoot,bank.load[i]);coast[i]=Loop(engineRoot,bank.coast[i]);}
  engineFilter=engineRoot.AddComponent<AudioLowPassFilter>();engineFilter.cutoffFrequency=7000;
  tunnelEcho=engineRoot.AddComponent<AudioEchoFilter>();tunnelEcho.delay=170;tunnelEcho.decayRatio=.24f;tunnelEcho.dryMix=1;tunnelEcho.wetMix=0;
  intake=Loop(gameObject,bank.intake);wind=Loop(gameObject,bank.wind);rolling=Loop(gameObject,bank.rolling);
  scrub=Loop(gameObject,bank.scrub);gravel=Loop(gameObject,bank.gravel);rain=Loop(gameObject,bank.rain);
  mechanical=gameObject.AddComponent<AudioSource>();mechanical.playOnAwake=false;mechanical.spatialBlend=0;mechanical.priority=32;
  cabinFilter=gameObject.AddComponent<AudioLowPassFilter>();cabinFilter.cutoffFrequency=22000;
  previousGear=car.gear;ready=true;
 }
 AudioSource Loop(GameObject parent,AudioClip clip){
  var source=parent.AddComponent<AudioSource>();source.clip=clip;source.loop=true;source.playOnAwake=false;
  source.spatialBlend=0;source.volume=0;source.priority=64;source.Play();return source;
 }
 void Volume(AudioSource source,float value,float dt,float rate=8){source.volume=Mathf.Lerp(source.volume,Mathf.Clamp01(value),1-Mathf.Exp(-rate*dt));}
 void Update(){
  if(!ready)return;
  float dt=Mathf.Min(Time.unscaledDeltaTime,.1f),drive=session.paused?.20f:session.menu?.45f:1;
  engineLoad=Mathf.Lerp(engineLoad,car.throttle,1-Mathf.Exp(-dt*10));
  if(car.gear!=previousGear){if(car.speed>4&&!session.menu&&!session.paused){mechanical.pitch=car.gear>previousGear?1:.90f;mechanical.PlayOneShot(bank.shift,session.engineVolume*.38f);ShiftSounds++;}previousGear=car.gear;}
  int lower=0;while(lower<bank.rpm.Length-2&&car.rpm>bank.rpm[lower+1])lower++;
  float blend=Mathf.InverseLerp(bank.rpm[lower],bank.rpm[lower+1],car.rpm);
  float loaded=Mathf.Sqrt(engineLoad),unloaded=Mathf.Sqrt(1-engineLoad);
  EngineLevel=0;
  for(int i=0;i<load.Length;i++){
   float weight=i==lower?Mathf.Cos(blend*Mathf.PI*.5f):i==lower+1?Mathf.Sin(blend*Mathf.PI*.5f):0;
   float pitch=Mathf.Clamp(car.rpm/bank.rpm[i],.55f,1.95f);load[i].pitch=pitch;coast[i].pitch=pitch;
   Volume(load[i],weight*loaded*session.engineVolume*.64f*drive,dt,18);
   Volume(coast[i],weight*unloaded*session.engineVolume*.40f*drive,dt,18);
   EngineLevel+=load[i].volume+coast[i].volume;
  }
  float tunnel=session.poiDirector&&session.poiDirector.CurrentDefinition&&session.poiDirector.CurrentDefinition.blocksRain?session.poiDirector.CurrentWeight:0;
  engineFilter.cutoffFrequency=Mathf.Lerp(3400,9500,engineLoad)*Mathf.Lerp(1,.69f,tunnel);
  tunnelEcho.wetMix=Mathf.Lerp(tunnelEcho.wetMix,tunnel*.23f,1-Mathf.Exp(-dt*4));
  cabinFilter.cutoffFrequency=Mathf.Lerp(22000,5100,tunnel);
  Volume(intake,Mathf.Pow(engineLoad,1.5f)*Mathf.InverseLerp(1800,8500,car.rpm)*session.engineVolume*.20f*drive,dt);
  intake.pitch=.75f+car.rpm/14000;
  WindLevel=(session.weather?session.weather.WindSpeed/12*.14f*session.environmentVolume*drive:0)+Mathf.Pow(Mathf.Clamp01(car.speed/280),1.7f)*session.environmentVolume*.64f*drive;
  Volume(wind,WindLevel,dt,3);
  Volume(rolling,Mathf.Sqrt(Mathf.Clamp01(car.speed/160))*session.environmentVolume*.33f*(1-offroad*.65f)*drive,dt);
  rolling.pitch=.70f+Mathf.Clamp01(car.speed/240)*.65f;
  ScrubLevel=Mathf.InverseLerp(.12f,.65f,car.maxSlip)*Mathf.InverseLerp(5,30,car.speed)*(1-offroad)*session.environmentVolume*.60f*drive;
  Volume(scrub,ScrubLevel,dt,12);scrub.pitch=Mathf.Lerp(.85f,1.05f,Mathf.Clamp01(car.speed/140));
  OffroadLevel=offroad*Mathf.InverseLerp(2,80,car.speed)*session.environmentVolume*.65f*drive;
  Volume(gravel,OffroadLevel,dt,10);gravel.pitch=.70f+Mathf.Clamp01(car.speed/100)*.5f;
  Volume(rain,(session.weather?session.weather.RainAmount*.70f:0)*session.environmentVolume*drive,dt,2);
  impactCooldown=Mathf.Max(0,impactCooldown-dt);suspensionCooldown=Mathf.Max(0,suspensionCooldown-dt);
 }
 void FixedUpdate(){
  if(!ready)return;float rough=0;int contacts=0;
  foreach(var wheel in car.wheels)if(wheel.GetGroundHit(out var hit)){
   contacts++;string surface=hit.collider.gameObject.name;
   if(surface!="Asphalt")rough+=1;
  }
  offroad=Mathf.Lerp(offroad,contacts>0?rough/contacts:0,Time.fixedDeltaTime*7);
  float vertical=Vector3.Dot(car.body.linearVelocity,car.transform.up),delta=Mathf.Abs(vertical-previousVerticalSpeed);previousVerticalSpeed=vertical;
  if(delta>1.5f&&contacts>0&&car.speed>8&&suspensionCooldown<=0&&!session.paused){mechanical.PlayOneShot(bank.suspension,Mathf.Clamp01(delta/7)*session.environmentVolume*.45f);suspensionCooldown=.25f;}
 }
 void OnCollisionEnter(Collision collision){
  if(!ready||impactCooldown>0||session.paused)return;
  float strength=collision.relativeVelocity.magnitude;if(strength<1.8f)return;
  mechanical.pitch=Mathf.Lerp(.85f,1.1f,Mathf.Clamp01(strength/18));
  mechanical.PlayOneShot(bank.impact,Mathf.Clamp01(strength/14)*session.environmentVolume*.8f);
  ImpactSounds++;impactCooldown=.22f;
 }
}
}
