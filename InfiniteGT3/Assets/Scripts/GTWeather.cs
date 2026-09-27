using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
namespace InfiniteGT {
// The single source of atmosphere and wind state. Speeds are metres/second.
[DefaultExecutionOrder(-80)]
public sealed class GTWeather : MonoBehaviour {
 public GTSession session;
 public Material wetRoadMaskSource, puddleMaterial, lightningMaterial;
 public Material[] groundMaterials;
 public AudioClip thunder;
 public Vector2 dryDuration=new Vector2(100,210),rainDuration=new Vector2(75,155);
 public float transitionSeconds=38;
 public float RainAmount {get;private set;}
 public float Wetness {get;private set;}
 public float CloudCover {get;private set;}
 public float WindSpeed {get;private set;}=2.5f;
 public Vector3 WindDirection {get;private set;}=new Vector3(.8f,0,.6f);
 public Vector3 WindVelocity=>WindDirection*WindSpeed;
 public bool Raining {get;private set;}
 public int Changes {get;private set;}
 public int LightningStrikes {get;private set;}
 public float SecondsToChange=>weatherTimer;
 public Material RuntimePuddle {get;private set;}
 float weatherTimer,windTimer,windTarget=3,windAngle=53,targetAngle=53,stormTimer,flash;
 float drySun;Color drySunColor;Material roadMaterial;Material[] ground;Color[] groundColors;
 Material terrainMaterial;readonly Color[] terrainColors=new Color[3];
 float appliedWet=-1,appliedCloud=-1,appliedRain=-1;Vector3 appliedWind=new Vector3(float.NaN,0,0);
 float environmentCloud=-1,nextEnvironmentUpdate;Color dryHorizon,dryZenith;
 Light lightning;LineRenderer bolt,branch;AudioSource thunderVoice;System.Random random;
 Fog fog;Exposure exposure;PhysicallyBasedSky sky;VolumetricClouds clouds;
 float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
 void Start(){
  random=new System.Random(Environment.TickCount);drySun=session.sun.intensity;drySunColor=session.sun.color;
  weatherTimer=Range(65,100);windTimer=Range(12,24);stormTimer=Range(9,20);
  roadMaterial=session.road.asphalt;
  if(wetRoadMaskSource)roadMaterial.SetTexture("_MaskMap",wetRoadMaskSource.GetTexture("_MaskMap"));
  if(puddleMaterial)RuntimePuddle=new Material(puddleMaterial);
  if(session.road.terrainSurface){terrainMaterial=new Material(session.road.terrainSurface);session.road.terrainSurface=terrainMaterial;for(int i=0;i<3;i++)terrainColors[i]=terrainMaterial.GetColor("_BaseColor"+i);}
  ground=new Material[groundMaterials.Length];groundColors=new Color[ground.Length];
  for(int i=0;i<ground.Length;i++){ground[i]=new Material(groundMaterials[i]);groundColors[i]=ground[i].GetColor("_BaseColor");}
  var profile=session.atmosphere.profile;profile.TryGet(out fog);profile.TryGet(out exposure);profile.TryGet(out sky);profile.TryGet(out clouds);
  if(sky){
   // Aerosol density invalidates HDRP's expensive atmosphere lookup tables.
   // Keep physical atmosphere constants stable; animate weather with the fog,
   // clouds and inexpensive sky-art controls instead of rebuilding those tables.
   sky.aerosolDensity.Override(.045f);dryHorizon=sky.horizonTint.value;dryZenith=sky.zenithTint.value;
   sky.updateMode.Override(EnvironmentUpdateMode.OnDemand);
  }
  if(clouds)clouds.cloudPreset=VolumetricClouds.CloudPresets.Custom;
  var go=new GameObject("Storm illumination");go.transform.SetParent(transform);lightning=go.AddComponent<Light>();lightning.type=LightType.Directional;lightning.color=new Color(.72f,.82f,1);lightning.shadows=LightShadows.None;lightning.intensity=0;go.AddComponent<HDAdditionalLightData>();
  bolt=CreateBolt("Lightning channel",.8f);branch=CreateBolt("Lightning branch",.34f);
  thunderVoice=gameObject.AddComponent<AudioSource>();thunderVoice.playOnAwake=false;thunderVoice.spatialBlend=0;
  Apply();
 }
 public Material GroundMaterial(int index)=>ground!=null&&index<ground.Length?ground[index]:groundMaterials[index];
 LineRenderer CreateBolt(string name,float width){var g=new GameObject(name);g.transform.SetParent(transform);var l=g.AddComponent<LineRenderer>();l.sharedMaterial=lightningMaterial;l.widthMultiplier=width;l.useWorldSpace=false;l.shadowCastingMode=ShadowCastingMode.Off;l.enabled=false;return l;}
 void Update(){if(random==null||session.paused||session.menu)return;Tick(Time.deltaTime);}
 void Tick(float dt){
  weatherTimer-=dt;if(weatherTimer<=0){Raining=!Raining;Changes++;weatherTimer=Raining?Range(rainDuration.x,rainDuration.y):Range(dryDuration.x,dryDuration.y);}
  // Clouds lead rainfall; surface water drains more slowly than precipitation stops.
  CloudCover=Mathf.MoveTowards(CloudCover,Raining?1:0,dt/transitionSeconds);
  float rainTarget=Raining?Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,.85f,CloudCover)):0;
  RainAmount=Mathf.MoveTowards(RainAmount,rainTarget,dt/(transitionSeconds*.55f));
  Wetness=Mathf.MoveTowards(Wetness,RainAmount,dt/(RainAmount>Wetness?24:85));
  windTimer-=dt;if(windTimer<=0){windTimer=Range(18,42);windTarget=Raining?Range(5,12):Range(1,6);targetAngle=windAngle+Range(-65,65);}
  WindSpeed=Mathf.MoveTowards(WindSpeed,windTarget,dt*.30f);windAngle=Mathf.MoveTowardsAngle(windAngle,targetAngle,dt*2.2f);
  WindDirection=new Vector3(Mathf.Sin(windAngle*Mathf.Deg2Rad),0,Mathf.Cos(windAngle*Mathf.Deg2Rad));
  stormTimer-=dt;if(RainAmount>.58f&&stormTimer<=0){stormTimer=Range(14,38);StartCoroutine(Strike());}
  Apply();
 }
 void Apply(){
  var car=session.car;car.wetness=Wetness;car.wet=Wetness>.32f;session.road.wetness=Wetness;
  // Do not invalidate material/volume state every frame during stable weather.
  // Transitions still update on every frame, with no quantization or extra delay.
  if(appliedWet!=Wetness){appliedWet=Wetness;
  roadMaterial.SetFloat("_Smoothness",Mathf.Lerp(.24f,.94f,Wetness));roadMaterial.SetFloat("_SmoothnessRemapMin",Mathf.Lerp(0,.48f,Wetness));roadMaterial.SetFloat("_SmoothnessRemapMax",Mathf.Lerp(.46f,.99f,Wetness));roadMaterial.SetFloat("_NormalScale",Mathf.Lerp(.60f,.19f,Wetness));roadMaterial.SetColor("_BaseColor",Color.Lerp(new Color(.62f,.64f,.66f),new Color(.20f,.23f,.25f),Wetness));
   if(RuntimePuddle){RuntimePuddle.SetColor("_BaseColor",new Color(.17f,.23f,.26f,Mathf.SmoothStep(0,.82f,Mathf.InverseLerp(.18f,.85f,Wetness))));RuntimePuddle.SetFloat("_Smoothness",.97f);}
   for(int i=0;i<ground.Length;i++){var color=groundColors[i]*Mathf.Lerp(1,.55f,Wetness);color.a=groundColors[i].a;ground[i].SetColor("_BaseColor",color);}
   if(terrainMaterial)for(int i=0;i<3;i++){var color=terrainColors[i]*Mathf.Lerp(1,.65f,Wetness);color.a=terrainColors[i].a;terrainMaterial.SetColor("_BaseColor"+i,color);terrainMaterial.SetFloat("_SmoothnessRemapMax"+i,Mathf.Lerp(.35f,.6f,Wetness));}
   Shader.SetGlobalFloat("_GTWetness",Wetness);
  }
  if(appliedCloud!=CloudCover){appliedCloud=CloudCover;
  session.sun.intensity=drySun*Mathf.Lerp(1,.19f,CloudCover);session.sun.color=Color.Lerp(drySunColor,new Color(.72f,.82f,1),CloudCover);
  if(exposure)exposure.fixedExposure.Override(Mathf.Lerp(11.55f,10.2f,CloudCover));
  if(fog){fog.meanFreePath.Override(Mathf.Lerp(1350,245,CloudCover));fog.albedo.Override(Color.Lerp(new Color(.82f,.84f,.78f),new Color(.52f,.63f,.71f),CloudCover));fog.baseHeight.Override(-25);fog.maximumHeight.Override(Mathf.Lerp(180,90,CloudCover));}
  if(sky){sky.horizonTint.Override(Color.Lerp(dryHorizon,dryHorizon*new Color(.78f,.85f,.94f),CloudCover));sky.zenithTint.Override(Color.Lerp(dryZenith,dryZenith*new Color(.74f,.81f,.90f),CloudCover));}
  if(clouds){clouds.densityMultiplier.Override(Mathf.Lerp(.28f,.72f,CloudCover));clouds.shapeFactor.Override(Mathf.Lerp(.91f,.48f,CloudCover));clouds.erosionFactor.Override(Mathf.Lerp(.82f,.48f,CloudCover));clouds.bottomAltitude.Override(Mathf.Lerp(1700,720,CloudCover));clouds.altitudeRange.Override(Mathf.Lerp(650,1100,CloudCover));}
  }
  // Only ambient/reflection cubemaps run on this cadence. Visible clouds, fog,
  // sunlight, rain and wet materials continue to interpolate every frame.
  // Always publish the final state even when the transition ends between updates.
  if(sky&&environmentCloud!=CloudCover&&(Time.unscaledTime>=nextEnvironmentUpdate||CloudCover==0||CloudCover==1)&&RenderPipelineManager.currentPipeline is HDRenderPipeline pipeline){
   pipeline.RequestSkyEnvironmentUpdate();environmentCloud=CloudCover;nextEnvironmentUpdate=Time.unscaledTime+.5f;
  }
  if(appliedRain!=RainAmount){appliedRain=RainAmount;if(session.rain){var e=session.rain.emission;e.rateOverTime=RainAmount*1500;if(RainAmount>.005f&&!session.rain.isPlaying)session.rain.Play();else if(RainAmount<=.005f&&session.rain.isPlaying)session.rain.Stop();}}
  if(appliedWind!=WindVelocity){appliedWind=WindVelocity;Shader.SetGlobalVector("_GTWind",new Vector4(appliedWind.x,appliedWind.y,appliedWind.z,WindSpeed));if(session.rain){var velocity=session.rain.velocityOverLifetime;velocity.enabled=true;velocity.space=ParticleSystemSimulationSpace.World;velocity.x=appliedWind.x*.55f;velocity.z=appliedWind.z*.55f;}}
  lightning.intensity=flash*95000;
 }
 IEnumerator Strike(){
  LightningStrikes++;var car=session.car;var end=car.transform.position+car.transform.forward*Range(310,540)+car.transform.right*Range(-240,240);end.y-=15;
  var points=new Vector3[11];for(int i=0;i<points.Length;i++){float f=i/10f;points[i]=transform.InverseTransformPoint(end+Vector3.up*(1-f)*Range(250,280)+new Vector3(i==10?0:Range(-12,12),0,Range(-8,8)));}
  bolt.positionCount=points.Length;bolt.SetPositions(points);branch.positionCount=4;branch.SetPositions(new[]{points[4],points[4]+new Vector3(25,-20,0),points[4]+new Vector3(39,-50,3),points[4]+new Vector3(62,-69,1)});
  lightning.transform.rotation=Quaternion.LookRotation((end-car.transform.position).normalized+Vector3.down);
  bolt.enabled=branch.enabled=true;flash=1;yield return new WaitForSeconds(.075f);flash=.08f;bolt.enabled=branch.enabled=false;yield return new WaitForSeconds(.095f);flash=.65f;bolt.enabled=true;yield return new WaitForSeconds(.10f);flash=0;bolt.enabled=branch.enabled=false;
  yield return new WaitForSeconds(Range(.8f,1.7f));if(thunder)thunderVoice.PlayOneShot(thunder,session.environmentVolume*Range(.55f,.85f));
 }
 // Automated capture/calibration seam; there is deliberately no player weather control.
 public void SetReviewWeather(bool wet){Raining=wet;CloudCover=RainAmount=Wetness=wet?1:0;weatherTimer=180;Apply();}
 public void BeginReviewTransition(bool wet){Raining=wet;weatherTimer=180;}
 public void ReviewLightning(){if(RainAmount>.58f)StartCoroutine(Strike());}
 void OnDestroy(){if(RuntimePuddle)Destroy(RuntimePuddle);if(terrainMaterial)Destroy(terrainMaterial);if(ground!=null)foreach(var m in ground)if(m)Destroy(m);Shader.SetGlobalVector("_GTWind",Vector4.zero);}
}
}
