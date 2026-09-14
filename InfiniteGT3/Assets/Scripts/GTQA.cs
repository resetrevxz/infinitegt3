using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
namespace InfiniteGT {
public class GTQA:MonoBehaviour {
 [Serializable] public class Report {public bool keyboardThrottle,gamepadThrottle,gamepadSteering,reverse,wetGripReduced,pause,grounded,braking;public float zero100=-1,zero160=-1,zero200=-1,topSpeed,brakingSeconds,averageFps,peakRpm,maxLaneError;public int absFrames,tcFrames,rebaseCount,chunksBuilt,errors;public string gpu,scope="Offscreen rendered WheelCollider calibration at 1280x720; virtual Input System devices; no physical controller or screen UI claim";}
 GTReviewCapture capture;GTCar car;GTRoad road;GTSession session;Keyboard keyboard;Gamepad gamepad;int inputMode;float clock,launch=-1;bool measure;Report report=new Report();List<float> frames=new List<float>();List<string> telemetry=new List<string>();string folder;
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Bootstrap(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"--qa")>=0)new GameObject("QA runner").AddComponent<GTQA>();}
 void Awake(){folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../../QA"));Directory.CreateDirectory(folder);car=FindFirstObjectByType<GTCar>();road=FindFirstObjectByType<GTRoad>();session=FindFirstObjectByType<GTSession>();road.calibration=true;car.transform.SetPositionAndRotation(new Vector3(1.55f,.15f,1120),Quaternion.identity);foreach(var t in FindObjectsByType<GTTraffic>(FindObjectsSortMode.None))t.gameObject.SetActive(false);Application.runInBackground=true;Application.targetFrameRate=60;capture=gameObject.AddComponent<GTReviewCapture>();capture.cameraToRender=car.driverCamera;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;report.gpu=SystemInfo.graphicsDeviceName;Application.logMessageReceived+=Log;telemetry.Add("seconds,speed_kmh,rpm,gear,slip,tc,abs,z");}
 void Log(string condition,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error)report.errors++;}
 IEnumerator Start(){yield return new WaitForSeconds(3);capture.Save(Path.Combine(folder,"menu.png"));session.Drive();yield return new WaitForSeconds(1);
 keyboard=InputSystem.AddDevice<Keyboard>();inputMode=1;yield return new WaitForSeconds(1);report.keyboardThrottle=car.throttle>.9f&&car.speed>2;inputMode=2;yield return new WaitForSeconds(3);inputMode=0;InputSystem.RemoveDevice(keyboard);keyboard=null;
 gamepad=InputSystem.AddDevice<Gamepad>();inputMode=3;yield return new WaitForSeconds(1);report.gamepadThrottle=car.throttle>.6f;report.gamepadSteering=car.steer>.02f;inputMode=4;yield return new WaitForSeconds(3);inputMode=0;InputSystem.RemoveDevice(gamepad);gamepad=null;
 car.externalInput=true;car.throttle=0;car.brake=1;car.steer=0;road.ResetCar();car.body.rotation=Quaternion.identity;yield return new WaitForSeconds(2);report.grounded=true;foreach(var w in car.wheels)report.grounded&=w.isGrounded;
 car.brake=0;car.throttle=1;launch=Time.fixedTime;measure=true;yield return new WaitForSeconds(55);measure=false;report.braking=car.speed>150;car.throttle=0;car.brake=1;float stop=Time.time;while(car.speed>1&&Time.time-stop<15)yield return null;report.brakingSeconds=Time.time-stop;report.braking&=car.speed<1&&report.brakingSeconds>.1f;
 float dry=car.wheels[2].sidewaysFriction.stiffness;session.Weather(true);yield return new WaitForSeconds(.5f);report.wetGripReduced=car.wheels[2].sidewaysFriction.stiffness<dry*.8f;capture.Save(Path.Combine(folder,"rain.png"));
 car.gear=0;car.brake=0;car.throttle=.4f;yield return new WaitForSeconds(3);report.reverse=Vector3.Dot(car.body.linearVelocity,car.transform.forward)<-1;car.throttle=0;car.brake=1;yield return new WaitForSeconds(3);session.Pause(true);Vector3 p=car.body.position;yield return new WaitForSecondsRealtime(.5f);report.pause=Vector3.Distance(p,car.body.position)<.001f;session.Pause(false);session.Weather(false);report.rebaseCount=road.rebaseCount;report.chunksBuilt=road.chunksBuilt;float sum=0;foreach(float f in frames)sum+=f;report.averageFps=frames.Count/Mathf.Max(sum,.01f);File.WriteAllText(Path.Combine(folder,"results.json"),JsonUtility.ToJson(report,true));File.WriteAllLines(Path.Combine(folder,"telemetry.csv"),telemetry);Debug.Log("GT_QA_COMPLETE "+JsonUtility.ToJson(report));capture.Save(Path.Combine(folder,"clear.png"));yield return new WaitForSeconds(1);
 #if !UNITY_EDITOR
 Application.Quit();
 #endif
 }
 void Update(){if(inputMode==1)InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));if(inputMode==2)InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.S));if(inputMode==3)InputSystem.QueueStateEvent(gamepad,new GamepadState{rightTrigger=.7f,leftStick=new Vector2(.25f,0)});if(inputMode==4)InputSystem.QueueStateEvent(gamepad,new GamepadState{leftTrigger=1});if(Time.time>5&&Time.timeScale>0)frames.Add(Time.unscaledDeltaTime);}
 void FixedUpdate(){if(!car)return;if(car.absActive)report.absFrames++;if(car.tcActive)report.tcFrames++;if(measure){
 // Hold the test lane using steering input; an unsteered 55-second launch can drift into scenery.
 float look=Mathf.Max(12,car.speed/3.6f*.8f);var aim=car.transform.InverseTransformPoint(road.Lane(road.RouteDistance+look,1.55f));float lockAngle=32*Mathf.Lerp(1,.15f,Mathf.Clamp01(car.speed/220));car.steer=Mathf.Clamp(Mathf.Atan2(2*2.457f*aim.x,look*look)*Mathf.Rad2Deg/lockAngle,-1,1);report.maxLaneError=Mathf.Max(report.maxLaneError,Mathf.Abs(car.body.position.x-1.55f));
 float t=Time.fixedTime-launch;report.topSpeed=Mathf.Max(report.topSpeed,car.speed);report.peakRpm=Mathf.Max(report.peakRpm,car.rpm);if(report.zero100<0&&car.speed>=100)report.zero100=t;if(report.zero160<0&&car.speed>=160)report.zero160=t;if(report.zero200<0&&car.speed>=200)report.zero200=t;clock+=Time.fixedDeltaTime;if(clock>.1f){clock=0;telemetry.Add(t.ToString("F2")+","+car.speed.ToString("F2")+","+car.rpm.ToString("F0")+","+car.gear+","+car.maxSlip.ToString("F3")+","+car.tcActive+","+car.absActive+","+road.RouteDistance.ToString("F1"));}}}
 void OnDestroy(){Application.logMessageReceived-=Log;if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(gamepad!=null)InputSystem.RemoveDevice(gamepad);}
}
}
