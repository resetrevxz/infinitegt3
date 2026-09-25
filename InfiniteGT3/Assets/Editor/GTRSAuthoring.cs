using System;
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace InfiniteGT {
public static class GTRSAuthoring {
    const string Model = "Assets/Art/Models/GT3RS.fbx";
    const string Folder = "Assets/GameData/GT3RS";

    [MenuItem("Infinite GT/Install Blender GT3 RS")]
    public static void Apply() {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode before authoring.");
        AssetDatabase.Refresh();
        var car = UnityEngine.Object.FindFirstObjectByType<GTCar>();
        if (!car || car.wheels.Length != 4 || !car.steeringWheel || !car.driverCamera) throw new InvalidOperationException("Original car bindings are required.");
        var mirrors = car.GetComponent<GTRearMirror>();
        if (!mirrors || !mirrors.mirror || car.GetComponentsInChildren<Renderer>().Count(r=>r.name.StartsWith("Mirror insert")) != 2) throw new InvalidOperationException("Three original mirrors are required.");
        Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
        var importer = AssetImporter.GetAtPath(Model) as ModelImporter;
        if (!importer) throw new InvalidOperationException("Run Tools/gt3rs.py first.");
        importer.importCameras = false; importer.importLights = false; importer.importAnimation = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.SaveAndReimport();
        var oldRS = car.transform.Find("Porsche 911 GT3 RS body");
        if (oldRS) UnityEngine.Object.DestroyImmediate(oldRS.gameObject);
        var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
        root.name = "Porsche 911 GT3 RS body"; root.transform.SetParent(car.transform, false); root.transform.localScale = new Vector3(-1,1,1);
        foreach (var r in root.GetComponentsInChildren<Renderer>()) {
            var mats = r.sharedMaterials;
            for (int i=0;i<mats.Length;i++) mats[i] = CreateMaterial(mats[i].name);
            r.sharedMaterials = mats;
        }
        foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.layer = 8;
        var legacy = car.transform.Find("Sculpted GT body");
        if (legacy) legacy.gameObject.SetActive(false); // Reversible; cockpit and mirrors are separate roots.
        var features = car.GetComponent<GTRSFeatures>();
        if (!features) features = car.gameObject.AddComponent<GTRSFeatures>();
        features.car = car;
        features.wingFlap = root.GetComponentsInChildren<Transform>().Single(t=>t.name == "RS_WingFlap");
        features.headlightSurfaces = root.GetComponentsInChildren<Renderer>().Where(r=>r.name!="Reverse LED" && r.sharedMaterials.Any(m=>m.name=="RS LED")).ToArray();
        features.reverseSurface = root.GetComponentsInChildren<Renderer>().Single(r=>r.name=="Reverse LED");
        features.tailSurfaces = root.GetComponentsInChildren<Renderer>().Where(r=>r.sharedMaterials.Any(m=>m.name=="RS Tail LED")).ToArray();
        var oldLights = car.transform.Find("RS headlight rig");
        if (oldLights) UnityEngine.Object.DestroyImmediate(oldLights.gameObject);
        var rig = new GameObject("RS headlight rig"); rig.transform.SetParent(car.transform,false);
        features.headlights = new Light[2];
        for (int i=0;i<2;i++) {
            var go = new GameObject(i==0 ? "Left LED low beam" : "Right LED low beam");
            go.transform.SetParent(rig.transform,false);go.transform.localPosition=new Vector3(i==0?-.69f:.69f,.67f,2.10f);go.transform.localRotation=Quaternion.Euler(5,0,0);
            var light=go.AddComponent<Light>();light.type=LightType.Spot;light.spotAngle=65;light.innerSpotAngle=32;light.range=65;light.color=new Color(.82f,.91f,1);light.shadows=LightShadows.None;
            go.AddComponent<HDAdditionalLightData>();light.lightUnit=UnityEngine.Rendering.LightUnit.Lumen;light.intensity=2400;features.headlights[i]=light;
        }
        // Pose wheel visuals for prefab/scene previews; gameplay continues using GetWorldPose.
        for(int i=0;i<4;i++) car.wheelVisuals[i].localPosition = new Vector3(car.wheels[i].transform.localPosition.x,.36f,car.wheels[i].transform.localPosition.z);
        EditorUtility.SetDirty(features); EditorUtility.SetDirty(car);
        EditorSceneManager.MarkSceneDirty(car.gameObject.scene);
        PrefabUtility.SaveAsPrefabAsset(car.gameObject,Folder+"/GT3RS Vehicle.prefab");
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(car.gameObject.scene);
        Debug.Log("GT3RS_INTEGRATED: original WheelColliders, cockpit, three mirrors, dashboard, steering and audio retained.");
    }
    static Material CreateMaterial(string name) {
        string path=Folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m) {m=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(m,path);}
        Color color=new Color(.02f,.025f,.03f);float smooth=.55f,metal=.0f;
        switch(name) {
            case "RS Ice Silver":color=new Color(.62f,.68f,.72f);metal=.75f;smooth=.78f;break;
            case "RS Carbon":color=new Color(.22f,.24f,.26f);metal=.35f;smooth=.55f;
                m.SetTexture("_BaseColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/carbon_weave.png"));m.SetTextureScale("_BaseColorMap",new Vector2(20,20));break;
            case "RS Guards Red":color=new Color(.65f,.014f,.008f);metal=.25f;smooth=.65f;break;
            case "RS Titanium":color=new Color(.29f,.31f,.34f);metal=.85f;break;
            case "RS Rear Glass":color=new Color(.012f,.026f,.033f);metal=.2f;smooth=.92f;break;
            case "RS Seat Fabric":color=new Color(.028f,.03f,.034f);smooth=.10f;break;
            case "RS LED":color=new Color(.7f,.85f,1);smooth=.8f;break;
            case "RS Tail LED":color=new Color(.7f,.006f,.003f);smooth=.8f;break;
            case "RS Recess":color=new Color(.006f,.009f,.012f);smooth=.2f;break;
        }
        m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
        if(name=="RS Ice Silver")m.SetFloat("_CoatMask",1);
        bool led=name=="RS LED";
        m.SetFloat("_DoubleSidedEnable",led?0:1);m.SetFloat("_CullMode",led?2:0);m.SetFloat("_CullModeForward",led?2:0);
        m.enableInstancing=true;HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);return m;
    }
}
}
