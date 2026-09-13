using UnityEngine;
namespace InfiniteGT {
public class GTAudio : MonoBehaviour {
 public GTCar car;public GTSession session;AudioSource[] engine;AudioSource wind,tires,rain;float[] bands={1800,3200,4800,6500,8400};
 void Start(){engine=new AudioSource[bands.Length];for(int i=0;i<engine.Length;i++)engine[i]=Source(EngineLoop(bands[i],i));wind=Source(Noise("Wind",.985f));tires=Source(Noise("Tyres",.55f));rain=Source(Noise("Rain",.8f));}
 AudioSource Source(AudioClip clip){var s=gameObject.AddComponent<AudioSource>();s.clip=clip;s.loop=true;s.volume=0;s.spatialBlend=0;s.Play();return s;}
 AudioClip EngineLoop(float rpm,int seed){const int rate=44100,n=88200;float[] data=new float[n];var rng=new System.Random(seed+942);float fundamental=Mathf.Round(rpm/60*3*2)/2;float noise=0;
 for(int j=0;j<n;j++){float t=j/(float)rate;noise=noise*.75f+((float)rng.NextDouble()*2-1)*.25f;float sum=0;for(int h=1;h<=10;h++)sum+=Mathf.Sin(2*Mathf.PI*fundamental*h*t+h*.31f)*(.3f/(h*.8f));data[j]=Mathf.Clamp(sum+noise*.10f,-1,1)*.7f;}
 var c=AudioClip.Create("Original flat six "+rpm,n,1,rate,false);c.SetData(data,0);return c;}
 AudioClip Noise(string name,float smooth){const int n=176400;float[] data=new float[n];var r=new System.Random(411);float last=0;for(int i=0;i<n;i++){float v=(float)r.NextDouble()*2-1;last=Mathf.Lerp(v,last,smooth);data[i]=last*(name=="Wind"?3:1);}var c=AudioClip.Create(name,n,1,44100,false);c.SetData(data,0);return c;}
 void Update(){if(engine==null)return;float total=0;for(int i=0;i<engine.Length;i++)total+=Mathf.Max(0,1-Mathf.Abs(car.rpm-bands[i])/2200);
 for(int i=0;i<engine.Length;i++){float weight=Mathf.Max(0,1-Mathf.Abs(car.rpm-bands[i])/2200)/Mathf.Max(total,.01f);engine[i].pitch=Mathf.Clamp(car.rpm/bands[i],.6f,1.6f);engine[i].volume=Mathf.Lerp(engine[i].volume,weight*session.engineVolume*(.14f+car.throttle*.45f),Time.unscaledDeltaTime*7);}
 wind.volume=Mathf.Pow(Mathf.Clamp01(car.speed/280),2)*session.environmentVolume*.7f;tires.volume=(Mathf.Clamp01(car.speed/120)*.13f+Mathf.Clamp01(car.maxSlip)*.20f)*session.environmentVolume;tires.pitch=.7f+car.speed/350;rain.volume=(car.wet?.35f:0)*session.environmentVolume;
 }
}
}
