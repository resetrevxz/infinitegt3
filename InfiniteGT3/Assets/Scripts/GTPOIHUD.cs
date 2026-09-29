using UnityEngine;
using UnityEngine.InputSystem;

namespace InfiniteGT {
// Kept separate from the cockpit UI so review controls never ship as road clutter.
public sealed class GTPOIHUD : MonoBehaviour {
    public GTSession session;
    public GTDriveMeter meter;
    public GTPOIDirector director;
    public bool showReviewTools;
    GUIStyle meterStyle,smallStyle,buttonStyle;
    Texture2D panel;

    void Update(){
        if(Keyboard.current!=null&&Keyboard.current.f10Key.wasPressedThisFrame)
            showReviewTools=!showReviewTools;
    }
    void EnsureStyles(){
        if(panel&&meterStyle!=null)return;
        if(!panel){panel=new Texture2D(1,1);panel.SetPixel(0,0,new Color(.018f,.028f,.036f,.76f));panel.Apply();}
        meterStyle=new GUIStyle(GUI.skin.label){fontSize=17,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleRight};
        meterStyle.normal.textColor=new Color(.88f,.91f,.88f);
        smallStyle=new GUIStyle(GUI.skin.label){fontSize=13};smallStyle.normal.textColor=new Color(.78f,.85f,.83f);
        buttonStyle=new GUIStyle(GUI.skin.button){fontSize=13};
    }
    void OnGUI(){
        if(!Application.isPlaying||!meter||!director||!session||session.menu||session.paused)return;
        EnsureStyles();
        float scale=Mathf.Max(.75f,Screen.height/900f);
        GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(scale,scale,1));
        float width=Screen.width/scale;
        GUI.DrawTexture(new Rect(width-210,16,190,32),panel);
        GUI.Label(new Rect(width-202,16,174,32),"DRIVE  "+meter.Value.ToString("0.0"),meterStyle);
        if(!showReviewTools)return;
        GUI.DrawTexture(new Rect(18,64,310,338),panel);
        GUI.Label(new Rect(30,72,288,24),"POI REVIEW   /   F10 to hide",smallStyle);
        GUI.Label(new Rect(30,97,288,23),"Seed "+director.seed+"   Chunks "+director.ActiveChunkCount,smallStyle);
        GUI.Label(new Rect(30,120,288,23),"Current: "+(director.CurrentDefinition?director.CurrentDefinition.displayName:"Normal road"),smallStyle);
        GUI.Label(new Rect(30,143,288,23),"Phase "+director.CurrentPhase+"   Blend "+director.CurrentWeight.ToString("0.00"),smallStyle);
        if(GUI.Button(new Rect(30,174,96,25),"Meter +100",buttonStyle))meter.SetReviewValue(meter.Value+100);
        if(GUI.Button(new Rect(132,174,92,25),"Meter +500",buttonStyle))meter.SetReviewValue(meter.Value+500);
        if(GUI.Button(new Rect(230,174,84,25),"Reset 0",buttonStyle))meter.SetReviewValue(0);
        bool unlock=GUI.Toggle(new Rect(30,204,280,25),director.unlockAllForReview,"Unlock completed POIs");
        if(unlock!=director.unlockAllForReview)director.SetUnlockAllForReview(unlock);
        if(director.definitions==null)return;
        for(int i=0;i<director.definitions.Length&&i<7;i++){
            var definition=director.definitions[i];if(!definition)continue;
            int column=i%2,row=i/2;
            if(GUI.Button(new Rect(30+column*143,234+row*38,136,31),definition.displayName,buttonStyle))
                director.ForceSpawn(definition.id);
        }
    }
    void OnDestroy(){if(panel)Destroy(panel);}
}
}
