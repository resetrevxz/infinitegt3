using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
namespace InfiniteGT {
// Explicit opt-in smoke check. No normal-game input, overlay or startup cost.
public sealed class GTEnvironmentQA:MonoBehaviour {
 [Serializable] public sealed class Report {
  public string scope="Focused 40-second drive with normal rendering and four offscreen captures; accelerated weather schedule, real WheelCollider input. Not a hardware performance benchmark.";
  public string runtime,gpu,quality;public int width,height;public string[] markers;public float[] meanMarkerMs;
  public float averageFPS,slowestFrameMs,meanMainThreadMs,meanRenderThreadMs;public int errors,automaticChanges,lightning,treeColliders,rockColliders,windPatches;public float distance,maxSpeed,peakWetness,windMin=100,windMax,grassMotion,bushMotion,fernMotion,puddleAlpha,wetGrip,dryGrip;public bool gradualRain,gradualWetness,pauseFreezesWeather,treeContact,rockContact,completed;
 }
 public Report report=new Report();GTSession session;GTWeather weather;GTCar car;GTRoad road;GTReviewCapture capture;string folder;double start;bool driving;int frameCount;double frameSeconds,mainMs,renderMs;Unity.Profiling.ProfilerRecorder mainRecorder,renderRecorder;float elapsed,nextTelemetry;Collider tree,rock;
 readonly System.Collections.Generic.List<Unity.Profiling.ProfilerRecorder> recorders=new System.Collections.Generic.List<Unity.Profiling.ProfilerRecorder>();double[] markerTotals;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Launch(){if(Environment.GetCommandLineArgs().Contains("--environment-qa"))new GameObject("Environment smoke check").AddComponent<GTEnvironmentQA>();}
 void Log(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error)report.errors++;}
 IEnumerator Start(){
  Application.logMessageReceived+=Log;mainRecorder=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Internal,"Main Thread",1);renderRecorder=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Internal,"Render Thread",1);folder=Path.GetFullPath(Path.Combine(Application.dataPath,Application.isEditor?"../../Builds/EnvironmentQA":"../../EnvironmentQA"));Directory.CreateDirectory(folder);
  yield return new WaitForSeconds(5);session=FindFirstObjectByType<GTSession>();car=session.car;road=session.road;weather=session.weather;session.Drive();car.externalInput=true;start=road.RouteDistance;
  report.runtime=Application.isEditor?"Unity Editor Play mode":"Windows Player";report.gpu=SystemInfo.graphicsDeviceName;report.quality=QualitySettings.names[QualitySettings.GetQualityLevel()];report.width=Screen.width;report.height=Screen.height;
  var handles=new System.Collections.Generic.List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(handles);var wanted=new[]{"Gfx.WaitForPresentOnGfxThread","Gfx.WaitForRenderThread","Physics.Simulate","BehaviourUpdate","Update.ScriptRunDelayedTasks","FrameTime.GPU","RenderLoop","SceneCulling","GPUResidentDrawer"};var names=new System.Collections.Generic.List<string>();foreach(var handle in handles){var description=Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(handle);if(wanted.Contains(description.Name)&&!names.Contains(description.Name)){names.Add(description.Name);recorders.Add(Unity.Profiling.ProfilerRecorder.StartNew(description.Category,description.Name,1));}}report.markers=names.ToArray();markerTotals=new double[recorders.Count];report.meanMarkerMs=new float[recorders.Count];
  capture=gameObject.AddComponent<GTReviewCapture>();capture.cameraToRender=car.driverCamera;capture.continuous=false;driving=true;
  foreach(var traffic in FindObjectsByType<GTTraffic>())traffic.gameObject.SetActive(false);
  var trees=road.GetComponentsInChildren<CapsuleCollider>().Where(c=>c.name.EndsWith("grove")).ToArray();report.treeColliders=trees.Length;tree=trees.OrderBy(c=>(c.transform.position-car.transform.position).sqrMagnitude).FirstOrDefault();
  var rocks=road.GetComponentsInChildren<MeshCollider>().Where(c=>c.convex).ToArray();report.rockColliders=rocks.Length;rock=rocks.OrderBy(c=>(c.transform.position-car.transform.position).sqrMagnitude).FirstOrDefault();
  report.windPatches=road.GetComponentsInChildren<GTWindPatch>().Length;
  var grass=road.GetComponentsInChildren<GTWindPatch>().Where(p=>p.name=="Tall wind grass").OrderBy(p=>(p.GetComponent<Renderer>().bounds.center-car.transform.position).sqrMagnitude).First();
  var bush=road.GetComponentsInChildren<GTWindPatch>().Where(p=>p.name=="Wind bushes").OrderBy(p=>(p.GetComponent<Renderer>().bounds.center-car.transform.position).sqrMagnitude).First();
  var fern=road.GetComponentsInChildren<MeshFilter>().Where(f=>f.name=="Static ferns").OrderBy(f=>(f.GetComponent<Renderer>().bounds.center-car.transform.position).sqrMagnitude).First();var gv=grass.ReadPositionsForReview();var bv=bush.ReadPositionsForReview();var fv=fern.sharedMesh.vertices;
  yield return new WaitForSeconds(2);capture.RequestSave(Path.Combine(folder,"dry.png"));report.dryGrip=car.wheels[2].sidewaysFriction.stiffness;
  typeof(GTWeather).GetField("weatherTimer",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(weather,1f);weather.transitionSeconds=6;weather.rainDuration=new Vector2(28,28);weather.dryDuration=new Vector2(100,100);
  bool savedRain=false;float until=Time.time+36;
  while(Time.time<until){
   report.peakWetness=Mathf.Max(report.peakWetness,weather.Wetness);report.windMin=Mathf.Min(report.windMin,weather.WindSpeed);report.windMax=Mathf.Max(report.windMax,weather.WindSpeed);report.maxSpeed=Mathf.Max(report.maxSpeed,car.speed);
   report.gradualRain|=weather.RainAmount>.1f&&weather.RainAmount<.9f;report.gradualWetness|=weather.Wetness>.1f&&weather.Wetness<.9f;
   if(weather.Wetness>.75f&&!savedRain){savedRain=true;report.wetGrip=car.wheels[2].sidewaysFriction.stiffness;report.puddleAlpha=weather.RuntimePuddle.GetColor("_BaseColor").a;capture.RequestSave(Path.Combine(folder,"rain.png"));weather.ReviewLightning();yield return new WaitForSeconds(.03f);capture.RequestSave(Path.Combine(folder,"lightning.png"));}
   yield return null;
  }
  report.averageFPS=(float)(frameCount/System.Math.Max(.001,frameSeconds));report.meanMainThreadMs=(float)(mainMs/System.Math.Max(1,frameCount));report.meanRenderThreadMs=(float)(renderMs/System.Math.Max(1,frameCount));driving=false;car.throttle=0;car.brake=1;report.distance=(float)(road.RouteDistance-start);report.automaticChanges=weather.Changes;report.lightning=weather.LightningStrikes;
  var gn=grass.ReadPositionsForReview();var bn=bush.ReadPositionsForReview();var fn=fern.sharedMesh.vertices;
  for(int i=0;i<gv.Length;i++)report.grassMotion=Mathf.Max(report.grassMotion,Vector3.Distance(gv[i],gn[i]));for(int i=0;i<bv.Length;i++)report.bushMotion=Mathf.Max(report.bushMotion,Vector3.Distance(bv[i],bn[i]));for(int i=0;i<fv.Length;i++)report.fernMotion=Mathf.Max(report.fernMotion,Vector3.Distance(fv[i],fn[i]));
  session.Pause(true);float rain=weather.RainAmount,wind=weather.WindSpeed;yield return new WaitForSecondsRealtime(.3f);report.pauseFreezesWeather=rain==weather.RainAmount&&wind==weather.WindSpeed;session.Pause(false);
  // Small physics probes verify actual solver contact against existing scenery, without moving the player's car into it.
  yield return ContactProbe(tree,true);yield return ContactProbe(rock,false);
  capture.RequestSave(Path.Combine(folder,"clearing.png"));report.completed=report.automaticChanges>=2&&report.errors==0&&report.gradualRain&&report.gradualWetness&&report.grassMotion>.005f&&report.bushMotion>0&&report.fernMotion==0&&report.treeContact&&report.rockContact&&report.pauseFreezesWeather;
  for(int i=0;i<markerTotals.Length;i++)report.meanMarkerMs[i]=(float)(markerTotals[i]/Math.Max(1,frameCount));File.WriteAllText(Path.Combine(folder,"results.json"),JsonUtility.ToJson(report,true));Debug.Log("GT_ENVIRONMENT_QA_COMPLETE "+JsonUtility.ToJson(report));yield return new WaitForEndOfFrame();car.externalInput=false;session.Pause(true);Destroy(capture);Destroy(this);
 }
 IEnumerator ContactProbe(Collider target,bool isTree){if(!target)yield break;var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.GetComponent<Renderer>().enabled=false;go.transform.localScale=Vector3.one*.4f;var b=target.bounds;go.transform.position=b.center+Vector3.right*(b.extents.x+.28f);var rb=go.AddComponent<Rigidbody>();rb.useGravity=false;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;rb.linearVelocity=Vector3.left*3;var probe=go.AddComponent<GTEnvironmentContact>();probe.target=target;yield return new WaitForSeconds(.25f);if(isTree)report.treeContact=probe.hit;else report.rockContact=probe.hit;Destroy(go);}
 void Update(){if(!driving)return;for(int i=0;i<recorders.Count;i++)markerTotals[i]+=recorders[i].LastValue/1000000.0;frameCount++;frameSeconds+=Time.unscaledDeltaTime;if(Time.unscaledTime>nextTelemetry){nextTelemetry=Time.unscaledTime+5;report.averageFPS=(float)(frameCount/System.Math.Max(.001,frameSeconds));report.meanMainThreadMs=(float)(mainMs/System.Math.Max(1,frameCount));report.meanRenderThreadMs=(float)(renderMs/System.Math.Max(1,frameCount));File.WriteAllText(Path.Combine(folder,"progress.json"),JsonUtility.ToJson(report,true));}report.slowestFrameMs=Mathf.Max(report.slowestFrameMs,Time.unscaledDeltaTime*1000);mainMs+=mainRecorder.LastValue/1000000.0;renderMs+=renderRecorder.LastValue/1000000.0;}
 void FixedUpdate(){if(!driving||!car)return;var target=road.Lane(road.RouteDistance+14,1.55f);var local=car.transform.InverseTransformPoint(target);car.steer=GTCar.InputForSteeringAngle(Mathf.Atan2(local.x,Mathf.Max(.1f,local.z))*Mathf.Rad2Deg,car.speed);car.throttle=Mathf.Clamp01((32-car.speed)*.055f);car.brake=Mathf.Clamp01((car.speed-36)*.10f);}
 void OnDestroy(){Application.logMessageReceived-=Log;mainRecorder.Dispose();renderRecorder.Dispose();foreach(var recorder in recorders)recorder.Dispose();}
}
public sealed class GTEnvironmentContact:MonoBehaviour {public Collider target;public bool hit;void OnCollisionEnter(Collision collision){if(collision.collider==target)hit=true;}}
}

