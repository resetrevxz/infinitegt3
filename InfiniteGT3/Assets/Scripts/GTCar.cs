using UnityEngine;
using UnityEngine.InputSystem;

namespace InfiniteGT {
public class GTCar : MonoBehaviour {
    public enum DriveMode { Normal, Sport, Track }
    public enum AssistLevel { Off, Sport, Full }
    public DriveMode driveMode=DriveMode.Sport;
    public AssistLevel tractionControl=AssistLevel.Full, stabilityControl=AssistLevel.Full;
    public bool antiLockBrakes=true, escActive;
    public int chassisSetting=1, differentialSetting=1;
    public WheelCollider[] wheels;
    public Transform[] wheelVisuals;
    public Transform steeringWheel, eye;
    public Camera driverCamera;
    public Rigidbody body;
    public float wetness;
    public bool automatic=true, vibration=true, driving, wet, externalInput;
    public float throttle, brake, steer, steerAssist, sensitivity=1, rpm=1000, speed, longitudinalAcceleration, maxSlip;
    public bool tcActive, absActive;
    public int gear=1;
    public float[] ratios={3.42f,3.75f,2.38f,1.72f,1.34f,1.11f,.96f,.84f};
    public float torqueScale=1, grip=1.35f;
    public AnimationCurve torque=new AnimationCurve(new Keyframe(1000,235),new Keyframe(3000,340),new Keyframe(5000,435),new Keyframe(6300,465),new Keyframe(7500,455),new Keyframe(8500,434),new Keyframe(9000,390));
    float filteredSteer, filteredThrottle, shiftTime, previousSpeed, lookYaw, lookPitch;
    JointSpring[] baseSprings;
    GTRSFeatures aero;
    public void CycleDriveMode(){driveMode=(DriveMode)(((int)driveMode+1)%3);SetChassis((int)driveMode);}
    public void CycleTraction(){tractionControl=(AssistLevel)(((int)tractionControl+2)%3);}
    public void CycleStability(){stabilityControl=(AssistLevel)(((int)stabilityControl+2)%3);}
    public void CycleAssists(){CycleTraction();CycleStability();}
    public void CycleDifferential(){differentialSetting=(differentialSetting+1)%3;}
    public void SetChassis(int setting){
        chassisSetting=Mathf.Clamp(setting,0,2);
        if(baseSprings==null||wheels==null)return;
        float spring=chassisSetting==0?.95f:chassisSetting==2?1.09f:1;
        float damping=chassisSetting==0?.88f:chassisSetting==2?1.18f:1;
        for(int i=0;i<Mathf.Min(wheels.Length,baseSprings.Length);i++)if(wheels[i]){
            var s=baseSprings[i];s.spring*=spring;s.damper*=damping;wheels[i].suspensionSpring=s;
        }
    }
    Vector3 headOffset; Quaternion wheelBase;
    void Awake(){body=GetComponent<Rigidbody>();aero=GetComponent<GTRSFeatures>();body.maxAngularVelocity=5;wheelBase=steeringWheel?steeringWheel.localRotation:Quaternion.identity;
        if(wheels!=null){baseSprings=new JointSpring[wheels.Length];for(int i=0;i<wheels.Length;i++)if(wheels[i])baseSprings[i]=wheels[i].suspensionSpring;SetChassis(chassisSetting);}
    }
    void Update(){
        if(!externalInput){
            var k=Keyboard.current; var g=Gamepad.current;
            if(driving){
                float forward=Mathf.Max(k!=null&&(k.wKey.isPressed||k.upArrowKey.isPressed)?1:0,g?.rightTrigger.ReadValue()??0);
                float backward=Mathf.Max(k!=null&&(k.sKey.isPressed||k.downArrowKey.isPressed)?1:0,g?.leftTrigger.ReadValue()??0);
                ApplyPedals(forward,backward,k!=null&&k.spaceKey.isPressed);
                steer=k!=null?((k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0)):0;
                float gs=g?.leftStick.x.ReadValue()??0; if(Mathf.Abs(gs)>.08f) steer=Mathf.Sign(gs)*Mathf.Pow(Mathf.InverseLerp(.08f,1,Mathf.Abs(gs)),1.55f);
                if(k!=null&&k.eKey.wasPressedThisFrame||g!=null&&g.rightShoulder.wasPressedThisFrame)Shift(1);
                if(k!=null&&k.qKey.wasPressedThisFrame||g!=null&&g.leftShoulder.wasPressedThisFrame)Shift(-1);
                if(!automatic&&(k!=null&&k.rKey.wasPressedThisFrame||g!=null&&g.buttonNorth.wasPressedThisFrame)) { if(speed<3)SelectDirection(gear==0?1:0); }
                if(k!=null&&k.mKey.wasPressedThisFrame)automatic=!automatic;
                Vector2 look=g?.rightStick.ReadValue()??Vector2.zero;
                if(Mouse.current!=null&&Mouse.current.rightButton.isPressed)look+=Mouse.current.delta.ReadValue()*.07f;
                lookYaw=Mathf.Lerp(lookYaw,look.x*55,Time.unscaledDeltaTime*5); lookPitch=Mathf.Lerp(lookPitch,-look.y*20,Time.unscaledDeltaTime*5);
            }else{throttle=0;brake=1;steer=0;}
        }
        if(driverCamera){driverCamera.transform.localRotation=Quaternion.Euler(lookPitch+3,lookYaw,0);}
        if(steeringWheel)steeringWheel.localRotation=wheelBase*Quaternion.Euler(0,0,-filteredSteer*170);
        for(int i=0;i<wheels.Length;i++)if(wheelVisuals!=null&&i<wheelVisuals.Length&&wheelVisuals[i]){ wheels[i].GetWorldPose(out var p,out var q);wheelVisuals[i].SetPositionAndRotation(p,q); }
        if(Gamepad.current!=null){float v=driving&&vibration?Mathf.Clamp01(maxSlip*.08f+(absActive?.17f:0)+(shiftTime>0?.12f:0)):0;Gamepad.current.SetMotorSpeeds(v*.65f,v);}
    }
    // Automatic pedals request a direction. Brake first; never reverse motor torque
    // while the car is still travelling at speed. Space is always brake-only.
    public void ApplyPedals(float forward,float backward,bool brakeOnly){
        forward=Mathf.Clamp01(forward);backward=Mathf.Clamp01(backward);
        if(!automatic){throttle=brakeOnly?0:forward;brake=brakeOnly?1:backward;return;}
        throttle=0;brake=0;
        if(brakeOnly||(forward>.05f&&backward>.05f)){brake=brakeOnly?1:Mathf.Max(forward,backward);return;}
        float signed=Vector3.Dot(body.linearVelocity,transform.forward),motion=body.linearVelocity.magnitude;
        if(forward>.05f){
            if(motion>.55f&&(gear==0||signed<-.35f)){brake=forward;return;}
            if(gear==0)SelectDirection(1);throttle=forward;
        }else if(backward>.05f){
            if(motion>.55f&&(gear>0||signed>.35f)){brake=backward;return;}
            if(gear>0)SelectDirection(0);throttle=backward;
        }
    }
    void SelectDirection(int next){gear=next;shiftTime=.18f;filteredThrottle=0;}
    public void Shift(int direction){if(shiftTime>0||gear==0)return; int next=Mathf.Clamp(gear+direction,1,7); float predicted=rpm*ratios[next]/ratios[gear];if(next!=gear&&predicted<9200){gear=next;shiftTime=.095f;}}
    public const float MaximumSteeringAngle=32;
    // Keep small corrections responsive; avoid excessive front-tire slip from
    // full keyboard lock at motorway speeds. WheelCollider forces still turn the car.
    public static float SteeringAngleLimit(float kmh)=>Mathf.Max(7,MaximumSteeringAngle/(1+Mathf.Pow(Mathf.Max(0,kmh)/90,2)));
    public static float SteeringResponse(float input,float kmh){
        float exponent=Mathf.Lerp(1,1.55f,Mathf.Clamp01(kmh/220));
        return Mathf.Sign(input)*Mathf.Pow(Mathf.Clamp01(Mathf.Abs(input)),exponent);
    }
    // Test drivers express a desired wheel angle through the same input contract.
    public static float InputForSteeringAngle(float degrees,float kmh){
        float exponent=Mathf.Lerp(1,1.55f,Mathf.Clamp01(kmh/220));
        return Mathf.Sign(degrees)*Mathf.Pow(Mathf.Min(Mathf.Abs(degrees),SteeringAngleLimit(kmh))/MaximumSteeringAngle,1/exponent);
    }
    void FixedUpdate(){
        float dt=Time.fixedDeltaTime; Vector3 local=transform.InverseTransformDirection(body.linearVelocity); speed=body.linearVelocity.magnitude*3.6f;
        longitudinalAcceleration=(local.z-previousSpeed)/dt; previousSpeed=local.z;
        float steeringTarget=SteeringResponse(Mathf.Clamp(steer*sensitivity+steerAssist,-1,1),speed);
        float modeSteering=driveMode==DriveMode.Normal?1.38f:driveMode==DriveMode.Sport?1.34f:1.16f;
        float steeringLimit=Mathf.Min(MaximumSteeringAngle,SteeringAngleLimit(speed)*modeSteering)/MaximumSteeringAngle;
        steeringTarget=Mathf.Clamp(steeringTarget,-steeringLimit,steeringLimit);
        float steeringRate=Mathf.Lerp(4.4f,2.35f,Mathf.Clamp01(speed/220));
        filteredSteer=Mathf.MoveTowards(filteredSteer,steeringTarget,dt*steeringRate);
        wheels[0].steerAngle=filteredSteer*MaximumSteeringAngle;wheels[1].steerAngle=filteredSteer*MaximumSteeringAngle;
        float pedal=driveMode==DriveMode.Normal?Mathf.Pow(throttle,1.55f):driveMode==DriveMode.Track?Mathf.Sqrt(throttle):throttle;
        filteredThrottle=Mathf.MoveTowards(filteredThrottle,pedal,dt*(driveMode==DriveMode.Normal?3.2f:driveMode==DriveMode.Track?7:5));
        if(brake>.05f)filteredThrottle=0;
        shiftTime=Mathf.Max(0,shiftTime-dt);
        float wrpm=(Mathf.Abs(wheels[2].rpm)+Mathf.Abs(wheels[3].rpm))*.5f;
        float coupled=wrpm*ratios[gear]*4.27f;
        float targetRpm=Mathf.Max(1000,coupled,filteredThrottle*Mathf.Lerp(5100,1000,Mathf.Clamp01(speed/55)));
        rpm=Mathf.MoveTowards(rpm,Mathf.Min(9200,targetRpm),dt*24000);
        if(automatic&&gear>0&&shiftTime<=0){if(rpm>8750&&gear<7)Shift(1);else if(rpm<3600&&gear>1)Shift(-1);}
        tcActive=false;absActive=false;escActive=false;maxSlip=0;
        float modeTorque=driveMode==DriveMode.Normal?.78f:driveMode==DriveMode.Track?1.12f:1;
        float drive=torque.Evaluate(rpm)*torqueScale*modeTorque*filteredThrottle*ratios[gear]*4.27f*.88f*(gear==0?-1:1);
        if(shiftTime>0||rpm>9050)drive=0;
        float lockGain=differentialSetting==0?.8f:differentialSetting==2?3.1f:2;
        float diff=Mathf.Clamp((wheels[2].rpm-wheels[3].rpm)*lockGain,-250,250);
        // Stability management applies individual wheel brakes, never a scripted yaw rotation.
        float yaw=Vector3.Dot(body.angularVelocity,transform.up);
        float desiredYaw=local.z*Mathf.Tan(filteredSteer*MaximumSteeringAngle*Mathf.Deg2Rad)/2.457f;
        float yawError=yaw-desiredYaw;
        float lateral=local.x;
        float escThreshold=stabilityControl==AssistLevel.Full?.32f:.58f;
        bool stabilize=stabilityControl!=AssistLevel.Off&&speed>16&&Mathf.Abs(yawError)>escThreshold&&Mathf.Abs(lateral)>1.1f;
        float escBrake=stabilize?Mathf.Min(1200,Mathf.Abs(yawError)*680+Mathf.Abs(lateral)*85):0;
        escActive=stabilize;
        for(int i=0;i<4;i++){
            var w=wheels[i];bool grounded=w.GetGroundHit(out WheelHit hit);
            float slip=grounded?Mathf.Abs(hit.forwardSlip):0;maxSlip=Mathf.Max(maxSlip,slip,grounded?Mathf.Abs(hit.sidewaysSlip):0);
            float modeGrip=driveMode==DriveMode.Normal?1.09f:driveMode==DriveMode.Sport?1.045f:1f;
            var ff=w.forwardFriction;ff.stiffness=grip*modeGrip*Mathf.Lerp(1,.70f,wetness);w.forwardFriction=ff;
            var sf=w.sidewaysFriction;sf.stiffness=grip*modeGrip*Mathf.Lerp(1,.69f,wetness);w.sidewaysFriction=sf;
            float motor=i<2?0:drive*.5f+(i==2?-diff:diff);
            float tcThreshold=tractionControl==AssistLevel.Full?.19f:.34f;
            if(i>=2&&tractionControl!=AssistLevel.Off&&slip>tcThreshold&&throttle>0&&grounded){motor*=Mathf.Clamp(1-(slip-tcThreshold)*(tractionControl==AssistLevel.Full?1.8f:1.1f),.18f,1);tcActive=true;}
            w.motorTorque=motor;
            float bt=brake*(i<2?3200:2200);
            if(escActive&&grounded){
                // Brake the outside front wheel for oversteer, inside rear for understeer.
                bool oversteer=Mathf.Sign(yawError)==Mathf.Sign(yaw);
                int target=oversteer?(yawError>0?1:0):(yawError>0?2:3);
                if(i==target)bt+=escBrake;
            }
            if(antiLockBrakes&&bt>1&&slip>.24f&&speed>8&&grounded){bt*=.22f;absActive=true;}
            if(throttle<.05f&&i>=2)bt+=Mathf.Clamp(rpm*.02f,20,150);
            if(!driving&&!externalInput)bt=2500;
            w.brakeTorque=bt;
        }
        AntiRoll(0,1,8500);AntiRoll(2,3,6800);
        Vector3 velocity=body.linearVelocity;float v=velocity.magnitude;
        float dragMode=driveMode==DriveMode.Normal?1.08f:driveMode==DriveMode.Track?.87f:1;
        float flap=aero?aero.WingAngle:0;
        float open=Mathf.Clamp01(-flap/18f),airbrake=Mathf.Clamp01(flap/38f);
        body.AddForce(-velocity*v*(.5f*1.225f*.862f*dragMode*(1-open*.18f+airbrake*.35f)));
        float down=1.30f*v*v;
        body.AddForceAtPosition(-transform.up*down*.38f,transform.TransformPoint(new Vector3(0,0,1.38f)));
        body.AddForceAtPosition(-transform.up*down*.62f*(1-open*.25f+airbrake*.25f),transform.TransformPoint(new Vector3(0,0,-1.077f)));
        if(v>.1f)body.AddForce(-velocity.normalized*1450*9.81f*.013f);
        if(eye){Vector3 desired=new Vector3(Mathf.Clamp(-local.x*.003f,-.014f,.014f),0,Mathf.Clamp(-longitudinalAcceleration*.002f,-.025f,.025f));headOffset=Vector3.Lerp(headOffset,desired,dt*7);eye.localPosition=new Vector3(-.36f,1.06f,-.86f)+headOffset;}
    }
    void AntiRoll(int l,int r,float strength){float a=1,b=1;bool ga=wheels[l].GetGroundHit(out var ha),gb=wheels[r].GetGroundHit(out var hb);if(ga)a=(-wheels[l].transform.InverseTransformPoint(ha.point).y-wheels[l].radius)/wheels[l].suspensionDistance;if(gb)b=(-wheels[r].transform.InverseTransformPoint(hb.point).y-wheels[r].radius)/wheels[r].suspensionDistance;float f=(a-b)*strength;if(ga)body.AddForceAtPosition(wheels[l].transform.up*-f,wheels[l].transform.position);if(gb)body.AddForceAtPosition(wheels[r].transform.up*f,wheels[r].transform.position);}
    void OnDisable(){Gamepad.current?.SetMotorSpeeds(0,0);}
}
}
