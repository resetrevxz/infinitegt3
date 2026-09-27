using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace InfiniteGT {
// Opt-in input/handling smoke test; no startup hook or normal-game overhead.
public sealed class GTDrivingChangesQA : MonoBehaviour {
    [Serializable] public sealed class Report {
        public string scope="Editor virtual keyboard/gamepad and real WheelCollider drive; short steering pulses, not a human handling or endurance certification.";
        public bool sReverses,wBrakesReverse,wDrivesForward,sBrakesForward,heldSReversesAfterStop,spaceBrakeOnly,bothPedalsBrake,automaticIgnoresR,manualSBrakes,manualRSelectsReverse,gamepadReverse,gamepadForward,mediumSteering,highSteering,completed;
        public float mediumSpeed,mediumWheelAngle,highSpeed,highWheelAngle;
        public int errors;
    }
    public Report report=new Report();
    GTCar car;GTSession session;GTRoad road;Keyboard keyboard;Gamepad gamepad;
    KeyboardState keys;GamepadState pad;bool laneFollow,priorAutomatic;float priorSensitivity;
    InputSettings.BackgroundBehavior background;
    void Log(string message,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception)report.errors++;}
    float SignedSpeed=>Vector3.Dot(car.body.linearVelocity,car.transform.forward);
    IEnumerator Start(){
        Application.logMessageReceived+=Log;
        session=FindFirstObjectByType<GTSession>();car=session.car;road=session.road;
        priorAutomatic=car.automatic;priorSensitivity=car.sensitivity;car.automatic=true;car.sensitivity=1;
        background=InputSystem.settings.backgroundBehavior;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        keyboard=InputSystem.AddDevice<Keyboard>();session.Drive();session.weather.SetReviewWeather(false);road.ResetCar();car.externalInput=false;
        keys=new KeyboardState(Key.Space);yield return new WaitForSeconds(.7f);
        keys=new KeyboardState(Key.S);yield return new WaitForSeconds(1.6f);report.sReverses=car.gear==0&&SignedSpeed<-1&&car.throttle>.9f;
        keys=new KeyboardState(Key.W);yield return new WaitForSeconds(.08f);report.wBrakesReverse=car.gear==0&&car.brake>.9f&&car.throttle==0;
        yield return new WaitForSeconds(2);report.wDrivesForward=car.gear>0&&SignedSpeed>1&&car.throttle>.9f;
        keys=new KeyboardState(Key.S);yield return new WaitForSeconds(.08f);report.sBrakesForward=car.gear>0&&car.brake>.9f&&car.throttle==0;
        yield return new WaitForSeconds(2.5f);report.heldSReversesAfterStop=car.gear==0&&SignedSpeed<-1;
        keys=new KeyboardState(Key.Space);yield return new WaitForSeconds(1.5f);report.spaceBrakeOnly=car.gear==0&&car.throttle==0&&car.brake==1&&car.speed<2;
        keys=new KeyboardState(Key.W,Key.S);yield return new WaitForSeconds(.2f);report.bothPedalsBrake=car.throttle==0&&car.brake==1;
        road.ResetCar();keys=new KeyboardState(Key.R);yield return new WaitForSeconds(.15f);report.automaticIgnoresR=car.gear==1;
        keys=new KeyboardState(Key.S);car.automatic=false;yield return new WaitForSeconds(.2f);report.manualSBrakes=car.gear==1&&car.throttle==0&&car.brake==1;
        keys=new KeyboardState(Key.R);yield return new WaitForSeconds(.15f);report.manualRSelectsReverse=car.gear==0;
        keys=new KeyboardState();car.automatic=true;road.ResetCar();gamepad=InputSystem.AddDevice<Gamepad>();
        pad=new GamepadState{leftTrigger=.7f};yield return new WaitForSeconds(1.6f);report.gamepadReverse=car.gear==0&&SignedSpeed<-.5f;
        pad=new GamepadState{rightTrigger=.7f};yield return new WaitForSeconds(2.5f);report.gamepadForward=car.gear>0&&SignedSpeed>.5f;
        pad=new GamepadState();car.externalInput=true;car.throttle=1;car.brake=0;laneFollow=true;
        yield return SteeringPulse(80,false);yield return SteeringPulse(120,true);
        laneFollow=false;car.throttle=0;car.brake=1;car.steer=0;
        report.completed=report.errors==0&&report.sReverses&&report.wBrakesReverse&&report.wDrivesForward&&report.sBrakesForward&&report.heldSReversesAfterStop&&report.spaceBrakeOnly&&report.bothPedalsBrake&&report.automaticIgnoresR&&report.manualSBrakes&&report.manualRSelectsReverse&&report.gamepadReverse&&report.gamepadForward&&report.mediumSteering&&report.highSteering;
        Directory.CreateDirectory("../Review");File.WriteAllText("../Review/driving-changes-qa.json",JsonUtility.ToJson(report,true));Debug.Log("GT_DRIVING_CHANGES_QA_COMPLETE "+JsonUtility.ToJson(report));
        session.Pause(true);Destroy(this);
    }
    IEnumerator SteeringPulse(float target,bool high){
        float until=Time.time+15;car.throttle=1;car.brake=0;laneFollow=true;
        while(car.speed<target&&Time.time<until)yield return null;
        laneFollow=false;car.steer=.20f;yield return new WaitForSeconds(.18f);
        float angle=car.wheels[0].steerAngle;bool valid=car.speed>=target-10&&angle>2&&angle<=GTCar.SteeringAngleLimit(car.speed)+.2f&&car.wheels[0].isGrounded&&car.wheels[1].isGrounded&&!float.IsNaN(car.body.position.x);
        if(high){report.highSpeed=car.speed;report.highWheelAngle=angle;report.highSteering=valid;}else{report.mediumSpeed=car.speed;report.mediumWheelAngle=angle;report.mediumSteering=valid;}
        laneFollow=true;
    }
    void Update(){if(keyboard!=null)InputSystem.QueueStateEvent(keyboard,keys);if(gamepad!=null)InputSystem.QueueStateEvent(gamepad,pad);}
    void FixedUpdate(){if(!laneFollow||!car)return;float look=Mathf.Max(12,car.speed/3.6f*.7f);var aim=car.transform.InverseTransformPoint(road.Lane(road.RouteDistance+look,1.55f));car.steer=GTCar.InputForSteeringAngle(Mathf.Atan2(2*2.457f*aim.x,look*look)*Mathf.Rad2Deg,car.speed);}
    void OnDestroy(){Application.logMessageReceived-=Log;if(keyboard!=null)InputSystem.RemoveDevice(keyboard);if(gamepad!=null)InputSystem.RemoveDevice(gamepad);InputSystem.settings.backgroundBehavior=background;if(car){car.automatic=priorAutomatic;car.sensitivity=priorSensitivity;car.externalInput=false;}}
}
}
