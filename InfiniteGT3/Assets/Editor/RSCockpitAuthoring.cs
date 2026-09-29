using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace InfiniteGT {
public static class RSCockpitAuthoring {
    const string Art="Assets/Art/Models/";
    const string Data="Assets/GameData/RSInterior/";

    [MenuItem("Infinite GT/Polish RS cockpit lighting")]
    public static void PolishLighting(){
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode first.");
        var car=UnityEngine.Object.FindAnyObjectByType<GTCar>();
        if(!car)throw new InvalidOperationException("GT vehicle missing.");
        var fill=car.transform.Find("Cabin reflected light");
        if(!fill||!fill.GetComponent<Light>())throw new InvalidOperationException("Cabin fill light missing.");
        fill.localPosition=new Vector3(0,.91f,-.18f);
        var light=fill.GetComponent<Light>();light.intensity=4200;light.range=3.6f;
        light.color=new Color(.9f,.93f,1);
        EditorUtility.SetDirty(light);
        EditorSceneManager.MarkSceneDirty(car.gameObject.scene);
        PrefabUtility.SaveAsPrefabAsset(car.gameObject,"Assets/GameData/GT3RS/GT3RS Vehicle.prefab");
        EditorSceneManager.SaveScene(car.gameObject.scene);
    }

    [MenuItem("Infinite GT/Repair RS cabin switch hitboxes")]
    public static void RepairSwitchColliders(){
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode first.");
        var car=UnityEngine.Object.FindFirstObjectByType<GTCar>();
        if(!car)throw new InvalidOperationException("GT vehicle missing.");
        var cabin=car.transform.Find("RS interactive interior");
        if(!cabin)throw new InvalidOperationException("RS interior missing.");
        foreach(var control in cabin.GetComponentsInChildren<GTCockpitSwitch>(true)){
            control.transform.SetParent(car.transform,true);
            control.transform.localScale=Vector3.one;
        }
        EditorSceneManager.MarkSceneDirty(car.gameObject.scene);
        EditorSceneManager.SaveScene(car.gameObject.scene);
    }

    [MenuItem("Infinite GT/Install RS interactive cockpit")]
    public static void Apply(){
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before installing the cockpit.");
        AssetDatabase.Refresh();
        var car=UnityEngine.Object.FindFirstObjectByType<GTCar>();
        if(!car||car.wheels==null||car.wheels.Length!=4||!car.driverCamera||!car.steeringWheel)
            throw new InvalidOperationException("The original WheelCollider car and first-person camera must be present.");
        var oldCockpit=car.transform.Find("Driver cockpit");
        var mirrors=car.GetComponent<GTRearMirror>();
        if(!oldCockpit||!mirrors||!mirrors.mirror)
            throw new InvalidOperationException("The original cockpit and live mirror surfaces must be present.");
        foreach(var oldControl in car.GetComponentsInChildren<GTCockpitSwitch>(true))
            if(oldControl.transform.parent==car.transform)UnityEngine.Object.DestroyImmediate(oldControl.gameObject);
        Directory.CreateDirectory(Data);
        foreach(var file in new[]{"RSInterior.fbx","RSSteering.fbx"}){
            var importer=AssetImporter.GetAtPath(Art+file) as ModelImporter;
            if(!importer)throw new FileNotFoundException(Art+file);
            importer.importCameras=false;importer.importLights=false;importer.importAnimation=false;
            importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
        }
        var current=car.transform.Find("RS interactive interior");
        if(current)UnityEngine.Object.DestroyImmediate(current.gameObject);
        var cabin=Instance("RSInterior.fbx",car.transform,"RS interactive interior");
        cabin.transform.localScale=new Vector3(-1,1,1);
        // The three original render-texture mirrors survive this replacement.
        foreach(var renderer in oldCockpit.GetComponentsInChildren<Renderer>()){
            bool keep=renderer.name.StartsWith("Mirror insert")||renderer.name=="Rear view reflection";
            renderer.enabled=keep;
        }
        var oldWheel=car.steeringWheel;
        var wheel=Instance("RSSteering.fbx",car.transform,"RS multifunction steering wheel");
        wheel.transform.localPosition=new Vector3(-.36f,.665f,-.075f);
        wheel.transform.localRotation=Quaternion.Euler(-14,0,0);
        car.steeringWheel=wheel.transform;
        UnityEngine.Object.DestroyImmediate(oldWheel.gameObject);
        var controls=car.GetComponent<GTCockpitControls>();
        if(!controls)controls=car.gameObject.AddComponent<GTCockpitControls>();
        controls.car=car;controls.exterior=car.GetComponent<GTRSFeatures>();controls.audio=car.GetComponent<GTAudio>();controls.road=UnityEngine.Object.FindFirstObjectByType<GTRoad>();
        controls.indicatorTick=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/rs_indicator_tick.wav");
        controls.controlClick=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/rs_control_click.wav");
        controls.assistChirp=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/rs_assist_chirp.wav");
        if(!controls.indicatorTick||!controls.controlClick||!controls.assistChirp)throw new FileNotFoundException("Generate Tools/rs_cabin_audio.py first.");
        // Four GT3 RS-inspired selectors: driving mode, PASM, differential, TC/ESC.
        Switch(wheel.transform,"PASM rotary",new Vector3(-.085f,.052f,-.048f),new Vector3(.060f,.052f,.055f),GTCockpitSwitch.Action.Suspension);
        Switch(wheel.transform,"Drive-mode rotary",new Vector3(.085f,.052f,-.048f),new Vector3(.060f,.052f,.055f),GTCockpitSwitch.Action.DriveMode);
        Switch(wheel.transform,"TC ESC rotary",new Vector3(-.085f,-.065f,-.048f),new Vector3(.060f,.052f,.055f),GTCockpitSwitch.Action.Assists);
        Switch(wheel.transform,"Differential rotary",new Vector3(.085f,-.065f,-.048f),new Vector3(.060f,.052f,.055f),GTCockpitSwitch.Action.Differential);
        Switch(wheel.transform,"Aero button",new Vector3(0,-.115f,-.063f),new Vector3(.053f,.035f,.042f),GTCockpitSwitch.Action.Aero);
        // Keep hitboxes under the positive-scale vehicle root; the art is mirrored.
        Switch(car.transform,"ABS console key",new Vector3(.12f,.512f,.025f),new Vector3(.060f,.044f,.045f),GTCockpitSwitch.Action.ABS);
        Switch(car.transform,"Lane guidance key",new Vector3(.19f,.512f,.025f),new Vector3(.060f,.044f,.045f),GTCockpitSwitch.Action.LaneGuide);
        Switch(car.transform,"Hazard switch",new Vector3(.38f,.609f,.385f),new Vector3(.065f,.055f,.06f),GTCockpitSwitch.Action.Hazard);
        Switch(car.transform,"Left indicator stalk",new Vector3(-.60f,.685f,-.04f),new Vector3(.13f,.050f,.08f),GTCockpitSwitch.Action.LeftSignal);
        Switch(car.transform,"Right indicator stalk",new Vector3(-.10f,.685f,-.04f),new Vector3(.13f,.050f,.08f),GTCockpitSwitch.Action.RightSignal);
        Switch(car.transform,"Headlight switch",new Vector3(-.67f,.738f,.292f),new Vector3(.095f,.058f,.072f),GTCockpitSwitch.Action.Headlights);
        var oldLamps=car.transform.Find("RS signal lamps");if(oldLamps)UnityEngine.Object.DestroyImmediate(oldLamps.gameObject);
        var lampRoot=new GameObject("RS signal lamps");lampRoot.transform.SetParent(car.transform,false);
        var amber=Material("RS amber lens",new Color(.36f,.12f,.002f),.72f,.05f);
        controls.leftLamps=new[]{Lamp(lampRoot.transform,"Front left indicator",new Vector3(-.74f,.70f,2.19f),amber),Lamp(lampRoot.transform,"Rear left indicator",new Vector3(-.76f,.76f,-1.96f),amber)};
        controls.rightLamps=new[]{Lamp(lampRoot.transform,"Front right indicator",new Vector3(.74f,.70f,2.19f),amber),Lamp(lampRoot.transform,"Rear right indicator",new Vector3(.76f,.76f,-1.96f),amber)};
        var cabinFill=car.transform.Find("Cabin reflected light");
        if(cabinFill&&cabinFill.GetComponent<Light>()){
            var light=cabinFill.GetComponent<Light>();light.intensity=3200;light.range=3.1f;light.color=new Color(.88f,.92f,1);
        }
        car.driveMode=GTCar.DriveMode.Sport;
        car.chassisSetting=1;car.differentialSetting=1;
        car.tractionControl=GTCar.AssistLevel.Full;
        car.stabilityControl=GTCar.AssistLevel.Full;
        car.antiLockBrakes=true;
        foreach(var obj in new UnityEngine.Object[]{car,mirrors,controls})EditorUtility.SetDirty(obj);
        EditorSceneManager.MarkSceneDirty(car.gameObject.scene);
        PrefabUtility.SaveAsPrefabAsset(car.gameObject,"Assets/GameData/GT3RS/GT3RS Vehicle.prefab");
        EditorSceneManager.SaveScene(car.gameObject.scene);AssetDatabase.SaveAssets();
        Debug.Log("RS_INTERACTIVE_COCKPIT_INSTALLED: mirror, gauges, first-person camera, exterior and WheelColliders retained.");
    }
    static GameObject Instance(string file,Transform parent,string name){
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(Art+file);
        var go=(GameObject)PrefabUtility.InstantiatePrefab(asset);go.name=name;go.transform.SetParent(parent,false);
        foreach(var r in go.GetComponentsInChildren<Renderer>()){
            var mats=r.sharedMaterials;
            for(int i=0;i<mats.Length;i++)mats[i]=CabinMaterial(mats[i]?mats[i].name:"RS shadow polymer");
            r.sharedMaterials=mats;
        }
        foreach(var t in go.GetComponentsInChildren<Transform>())t.gameObject.layer=8;
        return go;
    }
    static Material CabinMaterial(string source){
        string n=source.Replace(" (Instance)","");
        Color c=new Color(.025f,.027f,.03f);float smooth=.23f,metal=0;
        if(n.Contains("Race-Tex")){c=new Color(.17f,.18f,.19f);smooth=.12f;}
        else if(n.Contains("leather")){c=new Color(.16f,.16f,.165f);smooth=.34f;}
        else if(n.Contains("carbon")||n.Contains("weave")){c=new Color(.31f,.34f,.37f);smooth=.51f;metal=.38f;}
        else if(n.Contains("titanium")||n.Contains("silver")){c=new Color(.38f,.40f,.43f);smooth=.67f;metal=.8f;}
        else if(n.Contains("red")){c=new Color(.7f,.028f,.018f);smooth=.42f;}
        else if(n.Contains("glass")){c=new Color(.025f,.045f,.056f);smooth=.90f;metal=.45f;}
        else if(n.Contains("amber")){c=new Color(.70f,.26f,.004f);smooth=.65f;}
        else if(n.Contains("thread")){c=new Color(.39f,.41f,.42f);smooth=.2f;}
        return Material(n,c,smooth,metal);
    }
    static Material Material(string name,Color color,float smooth,float metal){
        var path=Data+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){mat=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(mat,path);}
        mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",smooth);mat.SetFloat("_Metallic",metal);
        if(name.Contains("carbon")||name.Contains("weave")){
            mat.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/carbon_weave.png"));
            mat.SetTextureScale("_BaseColorMap",new Vector2(9,9));
        }
        mat.enableInstancing=true;HDMaterial.ValidateMaterial(mat);EditorUtility.SetDirty(mat);return mat;
    }
    static void Switch(Transform parent,string name,Vector3 position,Vector3 size,GTCockpitSwitch.Action action){
        var go=new GameObject(name);go.layer=8;go.transform.SetParent(parent,false);
        go.transform.localPosition=position;
        var collider=go.AddComponent<BoxCollider>();collider.size=size;go.AddComponent<GTCockpitSwitch>().action=action;
    }
    static Renderer Lamp(Transform parent,string name,Vector3 position,Material mat){
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.layer=8;go.transform.SetParent(parent,false);
        go.transform.localPosition=position;go.transform.localScale=new Vector3(.17f,.04f,.013f);
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());var r=go.GetComponent<Renderer>();r.sharedMaterial=mat;return r;
    }
}
}
