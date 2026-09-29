using UnityEngine;
using UnityEngine.InputSystem;

namespace InfiniteGT {
// Dashboard/steering controls share one input path with the clickable cabin switches.
public sealed class GTCockpitControls : MonoBehaviour {
    public GTCar car;
    public GTRSFeatures exterior;
    public GTAudio audio;
    public GTRoad road;
    public AudioClip indicatorTick, controlClick, assistChirp;
    public Renderer[] leftLamps, rightLamps;
    public bool leftSignal, rightSignal, hazards;
    public bool laneGuidance;
    public bool interactionMode;
    public bool BlinkOn { get; private set; }
    public int IndicationTicks { get; private set; }
    AudioSource source;
    MaterialPropertyBlock block;
    float blinkClock;
    bool priorBlink;
    float nextAssistCue;
    readonly RaycastHit[] switchHits=new RaycastHit[16];
    static readonly int Emission=Shader.PropertyToID("_EmissiveColor");
    static readonly int BaseColor=Shader.PropertyToID("_BaseColor");

    void Awake(){
        if(!car)car=GetComponent<GTCar>();
        if(!exterior)exterior=GetComponent<GTRSFeatures>();
        source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.priority=28;
        block=new MaterialPropertyBlock();
    }
    void Update(){
        if(car.driving&&Time.timeScale>0&&!car.externalInput){
            var k=Keyboard.current;
            if(k!=null){
                if(k.tabKey.wasPressedThisFrame)interactionMode=!interactionMode;
                if(k.digit1Key.wasPressedThisFrame)SetMode(GTCar.DriveMode.Normal);
                if(k.digit2Key.wasPressedThisFrame)SetMode(GTCar.DriveMode.Sport);
                if(k.digit3Key.wasPressedThisFrame)SetMode(GTCar.DriveMode.Track);
                if(k.tKey.wasPressedThisFrame)Activate(GTCockpitSwitch.Action.Traction);
                if(k.yKey.wasPressedThisFrame)Activate(GTCockpitSwitch.Action.Stability);
                if(k.pKey.wasPressedThisFrame)Activate(GTCockpitSwitch.Action.Suspension);
                if(k.oKey.wasPressedThisFrame)Activate(GTCockpitSwitch.Action.Differential);
                if(k.bKey.wasPressedThisFrame)Activate(GTCockpitSwitch.Action.ABS);
                if(k.kKey.wasPressedThisFrame)Activate(GTCockpitSwitch.Action.LaneGuide);
                if(k.zKey.wasPressedThisFrame)Activate(GTCockpitSwitch.Action.LeftSignal);
                if(k.xKey.wasPressedThisFrame)Activate(GTCockpitSwitch.Action.RightSignal);
                if(k.cKey.wasPressedThisFrame)Activate(GTCockpitSwitch.Action.Hazard);
            }
            if(Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame&&car.driverCamera){
                var ray=interactionMode?car.driverCamera.ScreenPointToRay(Mouse.current.position.ReadValue()):new Ray(car.driverCamera.transform.position,car.driverCamera.transform.forward);
                int count=Physics.RaycastNonAlloc(ray,switchHits,2.5f);
                GTCockpitSwitch nearest=null;float distance=float.MaxValue;
                for(int i=0;i<count;i++){
                    var control=switchHits[i].collider.GetComponent<GTCockpitSwitch>();
                    if(control&&switchHits[i].distance<distance){nearest=control;distance=switchHits[i].distance;}
                }
                if(nearest)Activate(nearest.action);
            }
        }
        bool requested=hazards||leftSignal||rightSignal;
        if(requested)blinkClock+=Time.deltaTime;
        else blinkClock=0;
        BlinkOn=requested&&Mathf.Repeat(blinkClock,1.1f)<.55f;
        if(BlinkOn&&!priorBlink){Sound(indicatorTick,.48f);IndicationTicks++;}
        priorBlink=BlinkOn;
        SetLamp(leftLamps,BlinkOn&&(leftSignal||hazards));
        SetLamp(rightLamps,BlinkOn&&(rightSignal||hazards));
        if((car.tcActive||car.escActive||car.absActive)&&Time.time>=nextAssistCue){
            Sound(assistChirp,.12f);nextAssistCue=Time.time+.42f;
        }
    }
    void FixedUpdate(){
        if(!laneGuidance||!car.driving||!road||car.speed<25){car.steerAssist=0;return;}
        double z=road.RouteDistance;
        double ahead=z+Mathf.Clamp(car.speed*.26f,13,45);
        Vector3 target=road.Lane(ahead,1.55f);
        Vector3 toTarget=target-car.body.position;toTarget.y=0;
        float heading=Vector3.SignedAngle(car.transform.forward,toTarget,Vector3.up);
        float lateral=Vector3.Dot(car.body.position-road.Lane(z,1.55f),road.Right(z));
        float request=Mathf.Clamp(heading*.018f-lateral*.055f,-.42f,.42f);
        car.steerAssist=request*(1-Mathf.Clamp01(Mathf.Abs(car.steer)/.35f));
    }
    public void SetMode(GTCar.DriveMode next){if(car.driveMode==next)return;car.driveMode=next;car.SetChassis((int)next);Sound(controlClick,.55f);}
    public void Activate(GTCockpitSwitch.Action action){
        switch(action){
            case GTCockpitSwitch.Action.DriveMode:car.CycleDriveMode();break;
            case GTCockpitSwitch.Action.Suspension:car.SetChassis((car.chassisSetting+1)%3);break;
            case GTCockpitSwitch.Action.Differential:car.CycleDifferential();break;
            case GTCockpitSwitch.Action.Assists:car.CycleAssists();break;
            case GTCockpitSwitch.Action.Traction:car.CycleTraction();break;
            case GTCockpitSwitch.Action.Stability:car.CycleStability();break;
            case GTCockpitSwitch.Action.ABS:car.antiLockBrakes=!car.antiLockBrakes;break;
            case GTCockpitSwitch.Action.LaneGuide:laneGuidance=!laneGuidance;if(!laneGuidance)car.steerAssist=0;break;
            case GTCockpitSwitch.Action.LeftSignal:leftSignal=!leftSignal;rightSignal=false;hazards=false;break;
            case GTCockpitSwitch.Action.RightSignal:rightSignal=!rightSignal;leftSignal=false;hazards=false;break;
            case GTCockpitSwitch.Action.Hazard:hazards=!hazards;leftSignal=false;rightSignal=false;break;
            case GTCockpitSwitch.Action.Headlights:if(exterior)exterior.lightsOn=!exterior.lightsOn;break;
            case GTCockpitSwitch.Action.Aero:if(exterior)exterior.wingOpen=!exterior.wingOpen;break;
        }
        Sound(controlClick,.48f);
    }
    void Sound(AudioClip clip,float level){if(clip&&source)source.PlayOneShot(clip,level);}
    void SetLamp(Renderer[] lamps,bool on){
        if(lamps==null)return;
        if(block==null)block=new MaterialPropertyBlock();
        foreach(var lamp in lamps){if(!lamp)continue;lamp.GetPropertyBlock(block);block.SetColor(Emission,new Color(1,.3f,.005f)*(on?1800:0));block.SetColor(BaseColor,on?new Color(1,.52f,.04f):new Color(.33f,.12f,.005f));lamp.SetPropertyBlock(block);}
    }
}
}
