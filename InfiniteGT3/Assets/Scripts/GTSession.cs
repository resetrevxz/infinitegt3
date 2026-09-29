using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
namespace InfiniteGT {
public class GTSession : MonoBehaviour {
 public GTWeather weather; public GTCar car; public GTRoad road;public GTDriveMeter driveMeter;public GTPOIDirector poiDirector;public Light sun;public Volume atmosphere;public ParticleSystem rain;
 public bool menu=true,paused,settings;public float masterVolume=.7f,engineVolume=.8f,environmentVolume=.6f,fov=62;
 public int antialiasing=2;public bool vsync,motionBlur;public int graphics=1;public bool fullscreen=true;GUIStyle title,sub,button,label,value;Texture2D panel;string previousPage;Material runtimeAsphalt;GTCockpitControls cockpit;
 void Awake(){cockpit=car.GetComponent<GTCockpitControls>();runtimeAsphalt=new Material(road.asphalt);road.asphalt=runtimeAsphalt;fov=PlayerPrefs.GetFloat("fov",60);masterVolume=PlayerPrefs.GetFloat("master",.7f);engineVolume=PlayerPrefs.GetFloat("engine",.8f);environmentVolume=PlayerPrefs.GetFloat("environment",.6f);car.sensitivity=PlayerPrefs.GetFloat("sensitivity",1);car.automatic=PlayerPrefs.GetInt("automatic",1)==1;car.vibration=PlayerPrefs.GetInt("vibration",1)==1;graphics=PlayerPrefs.GetInt("graphics",1);antialiasing=PlayerPrefs.GetInt("antialiasing",2);vsync=PlayerPrefs.GetInt("vsync",0)==1;motionBlur=PlayerPrefs.GetInt("motionBlur",0)==1;Apply();}
 void Update(){var k=Keyboard.current;var g=Gamepad.current;if(k!=null&&k.escapeKey.wasPressedThisFrame||g!=null&&g.startButton.wasPressedThisFrame){if(settings)settings=false;else if(!menu)Pause(!paused);}if(menu&&!settings&&(k!=null&&k.enterKey.wasPressedThisFrame||g!=null&&g.buttonSouth.wasPressedThisFrame))Drive();
 if(!menu&&!paused){if(k!=null&&k.backspaceKey.wasPressedThisFrame||g!=null&&g.selectButton.wasPressedThisFrame)road.ResetCar();}
 car.driving=!menu&&!paused;Cursor.visible=menu||paused||settings||(cockpit&&cockpit.interactionMode);Cursor.lockState=CursorLockMode.None;AudioListener.volume=masterVolume*(paused?.35f:1);}
 public void Drive(){bool newRun=menu;bool hadRun=driveMeter&&driveMeter.Running;if(newRun&&driveMeter)driveMeter.BeginRun();if(newRun&&hadRun&&poiDirector)poiDirector.BeginRun();menu=false;settings=false;Pause(false);car.driving=true;}
 public void Pause(bool p){paused=p;Time.timeScale=p?0:1;car.driving=!menu&&!paused;if(p)Gamepad.current?.SetMotorSpeeds(0,0);}
 // Retained for existing automated vehicle calibration only. No input or menu calls it.
 public void Weather(bool wet){weather.SetReviewWeather(wet);}
 void Apply(){if(car.driverCamera)car.driverCamera.fieldOfView=fov;QualitySettings.SetQualityLevel(Mathf.Clamp(graphics,0,QualitySettings.names.Length-1),true);QualitySettings.vSyncCount=vsync?1:0;QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;if(car.driverCamera){var hd=car.driverCamera.GetComponent<HDAdditionalCameraData>();hd.antialiasing=antialiasing==0?HDAdditionalCameraData.AntialiasingMode.None:antialiasing==1?HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing:HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;hd.taaSharpenStrength=.35f;}if(atmosphere.profile.TryGet<MotionBlur>(out var blur))blur.intensity.Override(motionBlur?.15f:0);}
 void Save(){PlayerPrefs.SetFloat("fov",fov);PlayerPrefs.SetFloat("master",masterVolume);PlayerPrefs.SetFloat("engine",engineVolume);PlayerPrefs.SetFloat("environment",environmentVolume);PlayerPrefs.SetFloat("sensitivity",car.sensitivity);PlayerPrefs.SetInt("automatic",car.automatic?1:0);PlayerPrefs.SetInt("vibration",car.vibration?1:0);PlayerPrefs.SetInt("antialiasing",antialiasing);PlayerPrefs.SetInt("vsync",vsync?1:0);PlayerPrefs.SetInt("motionBlur",motionBlur?1:0);PlayerPrefs.SetInt("graphics",graphics);PlayerPrefs.Save();Apply();}
 void Styles(){if(title!=null&&panel)return;panel=new Texture2D(1,1);panel.SetPixel(0,0,new Color(.018f,.027f,.037f,.94f));panel.Apply();title=new GUIStyle(GUI.skin.label){fontSize=58,fontStyle=FontStyle.Bold};title.normal.textColor=new Color(.90f,.92f,.92f);sub=new GUIStyle(GUI.skin.label){fontSize=13};sub.normal.textColor=new Color(.55f,.65f,.68f);button=new GUIStyle(GUI.skin.button){fontSize=20,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(19,10,0,0)};button.normal.textColor=new Color(.9f,.92f,.92f);var flat=new Texture2D(1,1);flat.SetPixel(0,0,new Color(.07f,.09f,.105f));flat.Apply();button.normal.background=flat;button.hover.background=flat;button.active.background=flat;label=new GUIStyle(GUI.skin.label){fontSize=17};label.normal.textColor=new Color(.77f,.81f,.82f);value=new GUIStyle(label){alignment=TextAnchor.MiddleRight};}
 void OnGUI(){if(!Application.isPlaying)return;Styles();float s=Screen.height/900f;GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(s,s,1));float w=Screen.width/s;
 if(menu||paused||settings){GUI.DrawTexture(new Rect(0,0,settings?660:535,900),panel);GUI.Label(new Rect(48,53,460,26),"I N F I N I T E   G T     /     0 1",sub);
 if(settings){GUI.Label(new Rect(48,101,540,76),"Settings",title);float y=208;
 Slider("Field of view",ref fov,48,82,ref y);Slider("Master volume",ref masterVolume,0,1,ref y);Slider("Engine volume",ref engineVolume,0,1,ref y);Slider("Environment volume",ref environmentVolume,0,1,ref y);Slider("Steering sensitivity",ref car.sensitivity,.4f,1.5f,ref y);
 car.automatic=GUI.Toggle(new Rect(50,y,470,29),car.automatic,"  Automatic transmission",label);y+=36;car.vibration=GUI.Toggle(new Rect(50,y,470,29),car.vibration,"  Controller vibration",label);y+=44;
 GUI.Label(new Rect(50,y,170,28),"Graphics",label);int next=GUI.SelectionGrid(new Rect(225,y,365,32),graphics,new[]{"Performance","Balanced","High"},3);if(next!=graphics){graphics=next;Apply();}y+=48;
 GUI.Label(new Rect(50,y,170,28),"Anti-aliasing",label);int aa=GUI.SelectionGrid(new Rect(225,y,365,32),antialiasing,new[]{"Off","SMAA","TAA"},3);if(aa!=antialiasing){antialiasing=aa;Apply();}y+=46;bool sync=GUI.Toggle(new Rect(50,y,245,29),vsync,"  V-sync",label);bool mb=GUI.Toggle(new Rect(315,y,280,29),motionBlur,"  Motion blur",label);if(sync!=vsync||mb!=motionBlur){vsync=sync;motionBlur=mb;Apply();}y+=38;
 if(GUI.Button(new Rect(50,y,260,34),"1920 × 1080"))Screen.SetResolution(1920,1080,Screen.fullScreen);if(GUI.Button(new Rect(330,y,260,34),"1280 × 720"))Screen.SetResolution(1280,720,Screen.fullScreen);y+=45;
 bool fs=GUI.Toggle(new Rect(50,y,500,29),Screen.fullScreen,"  Fullscreen",label);if(fs!=Screen.fullScreen)Screen.fullScreen=fs;
 if(GUI.Button(new Rect(50,800,540,48),"Save & back",button)){Save();settings=false;}
 }else{GUI.Label(new Rect(45,123,480,83),paused?"Take a breath.":"The open road.",title);GUI.Label(new Rect(50,225,450,80),"A flat-six. A ribbon of asphalt.\nNothing to chase.",label);
 float y=365;if(GUI.Button(new Rect(50,y,425,55),paused?"Resume drive":"Drive",button)){Drive();}y+=70;if(GUI.Button(new Rect(50,y,425,55),"Settings",button))settings=true;y+=70;
 if(paused){if(GUI.Button(new Rect(50,y,425,55),"Restart on road",button)){road.ResetCar();if(driveMeter)driveMeter.BeginRun();if(poiDirector)poiDirector.BeginRun();Drive();}y+=70;if(GUI.Button(new Rect(50,y,425,55),"Main menu",button)){menu=true;Pause(false);road.ResetCar();}}
 else if(GUI.Button(new Rect(50,y,425,55),"Quit",button)){
 #if UNITY_EDITOR
 UnityEditor.EditorApplication.isPlaying=false;
 #else
 Application.Quit();
 #endif
 }
 GUI.Label(new Rect(50,759,440,30),"EUROPEAN FOOTHILLS  /  LATE AFTERNOON",sub);GUI.Label(new Rect(50,787,475,95),(car.automatic?"W drive   ·   S brake/reverse":"WASD drive   ·   Q/E shift   ·   R reverse")+"   ·   1/2/3 modes\nZ/X indicators   ·   C hazards   ·   L lamps   ·   F aero   ·   B ABS\nT/Y TC/ESC   ·   P suspension   ·   O differential   ·   K lane guide\nTab show cursor   ·   Click cabin switches   ·   Backspace recover   ·   Esc pause",sub);
 }}
 }

 void Slider(string text,ref float v,float a,float b,ref float y){GUI.Label(new Rect(50,y,260,30),text,label);GUI.Label(new Rect(495,y,95,30),v.ToString("0.00"),value);v=GUI.HorizontalSlider(new Rect(310,y+10,170,25),v,a,b);y+=50;}
 void OnDestroy(){if(runtimeAsphalt)Destroy(runtimeAsphalt);Time.timeScale=1;Gamepad.current?.SetMotorSpeeds(0,0);}
}
}
