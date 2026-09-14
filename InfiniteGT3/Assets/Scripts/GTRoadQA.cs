using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace InfiniteGT {
// A bounded test driver applies only throttle, brake and steering inputs to the real car.
// It never sets gameplay velocity or yaw. The component exists only with --road-qa.
public class GTRoadQA:MonoBehaviour {
 [Serializable] public class Report {
  public string scope="Offscreen 1280x720 curved-road QA; input controller drives real WheelColliders; not a human handling review";
  public float distance,maxLaneError,meanLaneError,maxSpeed,renderedFps;public int samples,ungroundedSteps,errors,rebaseCount,chunksBuilt;public bool completed,wetSegment;
 }
 GTCar car;GTRoad road;GTSession session;GTReviewCapture capture;Report report=new Report();string folder;double start;float elapsed;bool running;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Bootstrap(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"--road-qa")>=0)new GameObject("Curved road QA").AddComponent<GTRoadQA>();}
 void Awake(){folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../RoadQA"));Directory.CreateDirectory(folder);car=FindFirstObjectByType<GTCar>();road=FindFirstObjectByType<GTRoad>();session=FindFirstObjectByType<GTSession>();Application.runInBackground=true;Application.targetFrameRate=60;foreach(var traffic in FindObjectsByType<GTTraffic>(FindObjectsSortMode.None))traffic.gameObject.SetActive(false);capture=gameObject.AddComponent<GTReviewCapture>();capture.cameraToRender=car.driverCamera;Application.logMessageReceived+=Log;}
 void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception)report.errors++;}
 IEnumerator Start(){yield return new WaitForSeconds(4);session.Drive();car.externalInput=true;start=road.RouteDistance;running=true;capture.Save(Path.Combine(folder,"01-cutting.png"));bool second=false,third=false;
  while(road.RouteDistance-start<900&&elapsed<180){yield return null;elapsed+=Time.deltaTime;
   if(!second&&road.RouteDistance-start>360){capture.Save(Path.Combine(folder,"02-linked-bends.png"));second=true;}
   if(!third&&road.RouteDistance-start>690){session.Weather(true);report.wetSegment=true;third=true;}
  }
  running=false;car.throttle=0;car.brake=1;yield return new WaitForSeconds(3);capture.Save(Path.Combine(folder,"03-wet-woodland.png"));report.distance=(float)(road.RouteDistance-start);report.completed=report.distance>=900;report.meanLaneError/=Mathf.Max(1,report.samples);report.rebaseCount=road.rebaseCount;report.chunksBuilt=road.chunksBuilt;report.renderedFps=capture.renderedFrames/Mathf.Max(.01f,capture.renderSeconds);File.WriteAllText(Path.Combine(folder,"results.json"),JsonUtility.ToJson(report,true));Debug.Log("GT_ROAD_QA_COMPLETE "+JsonUtility.ToJson(report));
 #if !UNITY_EDITOR
 Application.Quit();
 #endif
 }
 void FixedUpdate(){if(!running)return;double z=road.RouteDistance;float v=car.speed/3.6f,look=Mathf.Max(10,v*.65f);var target=car.transform.InverseTransformPoint(road.Lane(z+look,1.55f));float wheelAngle=Mathf.Atan2(2*2.457f*target.x,look*look)*Mathf.Rad2Deg;float lockAngle=32*Mathf.Lerp(1,.15f,Mathf.Clamp01(car.speed/220));car.steer=Mathf.Clamp(wheelAngle/lockAngle,-1,1);
  float bend=Mathf.Abs(Vector3.SignedAngle(road.Tangent(z),road.Tangent(z+45),Vector3.up));float desired=Mathf.Lerp(car.wet?62:83,42,Mathf.InverseLerp(4,18,bend));car.throttle=Mathf.Clamp01((desired-car.speed)*.07f+.13f);car.brake=Mathf.Clamp01((car.speed-desired)*.1f);
  float error=Mathf.Abs(Vector3.Dot(car.transform.position-road.Lane(z,1.55f),road.Right(z)));report.maxLaneError=Mathf.Max(error,report.maxLaneError);report.meanLaneError+=error;report.samples++;report.maxSpeed=Mathf.Max(report.maxSpeed,car.speed);foreach(var wheel in car.wheels)if(!wheel.isGrounded){report.ungroundedSteps++;break;}
 }
 void OnDestroy(){Application.logMessageReceived-=Log;}
}
}
