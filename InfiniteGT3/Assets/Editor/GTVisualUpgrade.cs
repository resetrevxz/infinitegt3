using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace InfiniteGT {
public static class GTVisualUpgrade {
 const string D="Assets/GameData/",A="Assets/Art/";
 static Texture2D Texture(string name,bool normal=false,bool linear=false){string path=A+"Textures/"+name;var imp=AssetImporter.GetAtPath(path) as TextureImporter;if(!imp)return null;var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;if(imp.textureType!=type||imp.sRGBTexture==linear||imp.anisoLevel!=8){imp.textureType=type;imp.sRGBTexture=!linear;imp.alphaSource=TextureImporterAlphaSource.FromInput;imp.alphaIsTransparency=!normal&&!linear;imp.maxTextureSize=2048;imp.anisoLevel=8;imp.SaveAndReimport();}return AssetDatabase.LoadAssetAtPath<Texture2D>(path);}
 static Material Material(string name,Color c,float smooth,float metal=0){var m=AssetDatabase.LoadAssetAtPath<Material>(D+name+".mat");if(!m){m=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(m,D+name+".mat");}m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",metal);m.enableInstancing=true;EditorUtility.SetDirty(m);return m;}
 static void Remap(GameObject go){foreach(var r in go.GetComponentsInChildren<Renderer>()){var mats=r.sharedMaterials;for(int i=0;i<mats.Length;i++){string n=mats[i].name;var existing=AssetDatabase.LoadAssetAtPath<Material>(D+n+".mat");if(!existing){Color c=new Color(.07f,.08f,.09f);float smooth=.4f,metal=0;if(n.Contains("bronze")){c=new Color(.31f,.24f,.15f);smooth=.5f;metal=.8f;}if(n.Contains("Tyre")){c=new Color(.022f,.024f,.026f);smooth=.18f;}if(n.Contains("lamp")){c=n.Contains("Tail")?new Color(.45f,.015f,.008f):new Color(.45f,.58f,.67f);smooth=.83f;metal=.5f;}existing=Material(n,c,smooth,metal);}mats[i]=existing;}r.sharedMaterials=mats;}}
 static GameObject Import(string file,Transform parent){string path=A+"Models/"+file;var importer=AssetImporter.GetAtPath(path) as ModelImporter;if(!importer)throw new Exception("Missing "+path);if(!importer.isReadable){importer.isReadable=true;importer.SaveAndReimport();}var g=PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path)) as GameObject;g.transform.SetParent(parent,false);Remap(g);return g;}
 static GameObject Prop(string name,bool alpha){var root=Import(name+".fbx",null);var m=Material(name,Color.white,.3f);m.SetTexture("_BaseColorMap",Texture(name+"_diff.png"));m.SetTexture("_NormalMap",Texture(name+"_normal.png",true));m.EnableKeyword("_NORMALMAP");m.EnableKeyword("_NORMALMAP_TANGENT_SPACE");if(alpha){m.SetFloat("_AlphaCutoffEnable",1);m.SetFloat("_AlphaCutoff",.35f);m.EnableKeyword("_ALPHATEST_ON");m.SetFloat("_DoubleSidedEnable",1);m.SetFloat("_CullMode",0);m.SetFloat("_CullModeForward",0);m.EnableKeyword("_DOUBLESIDED_ON");}foreach(var r in root.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>m).ToArray();var asset=PrefabUtility.SaveAsPrefabAsset(root,D+name+".prefab");UnityEngine.Object.DestroyImmediate(root);return asset;}
 [MenuItem("Infinite GT/Apply visual refinement")]
 public static void Apply(){AssetDatabase.Refresh();var car=UnityEngine.Object.FindFirstObjectByType<GTCar>();var road=UnityEngine.Object.FindFirstObjectByType<GTRoad>();var session=UnityEngine.Object.FindFirstObjectByType<GTSession>();
 var cockpit=car.transform.Find("Driver cockpit");if(cockpit){PrefabUtility.UnpackPrefabInstance(cockpit.gameObject,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);cockpit.localScale=new Vector3(-1,1,1);foreach(var r in cockpit.GetComponentsInChildren<Renderer>())if(r.name=="Bonnet"||r.name.StartsWith("Front fender"))UnityEngine.Object.DestroyImmediate(r.gameObject);}
 var body=Import("GTBody.fbx",car.transform);body.name="Sculpted GT body";body.transform.localScale=new Vector3(-1,1,1);
 for(int i=0;i<4;i++){var pivot=car.wheelVisuals[i];while(pivot.childCount>0)UnityEngine.Object.DestroyImmediate(pivot.GetChild(0).gameObject);var wheel=Import("GTWheel.fbx",pivot);wheel.transform.localScale=Vector3.one*(car.wheels[i].radius/.356f);}
 var leather=Material("Alcantara",new Color(.65f,.65f,.68f),.13f);leather.SetTexture("_BaseColorMap",Texture("alcantara_grain.png"));leather.SetTextureScale("_BaseColorMap",new Vector2(28,28));
 var carbon=Material("Carbon",new Color(.5f,.55f,.60f),.48f,.38f);carbon.SetTexture("_BaseColorMap",Texture("carbon_weave.png"));carbon.SetTextureScale("_BaseColorMap",new Vector2(16,16));
 Material("Black polymer",new Color(.014f,.018f,.022f),.12f);
 var silver=Material("GT silver",new Color(.43f,.48f,.51f),.83f,.80f);silver.SetFloat("_CoatMask",.75f);
 foreach(var pair in new[]{("Asphalt","asphalt_02"),("Shoulder","forest_floor"),("Forest floor","leafy_grass"),("Rock","rock_face")}){var m=AssetDatabase.LoadAssetAtPath<Material>(D+pair.Item1+".mat");m.SetTexture("_MaskMap",Texture(pair.Item2+"_mask.png",false,true));m.EnableKeyword("_MASKMAP");m.SetFloat("_NormalScale",pair.Item1=="Asphalt"?.55f:.7f);m.SetFloat("_SmoothnessRemapMin",0);m.SetFloat("_SmoothnessRemapMax",pair.Item1=="Asphalt"?.6f:.45f);}
 Material("Pine twig",new Color(.40f,.52f,.36f),.3f);session.sun.color=Color.white;road.meadow.SetColor("_BaseColor",new Color(.34f,.42f,.32f));road.shoulder.SetColor("_BaseColor",new Color(.53f,.49f,.42f));road.fernPrefab=Prop("Fern",true);road.rockPrefab=Prop("MossRock",false);
 var dash=car.GetComponent<GTDashboard>();if(!dash)dash=car.gameObject.AddComponent<GTDashboard>();dash.car=car;
 var mirror=car.GetComponent<GTRearMirror>();if(!mirror)mirror=car.gameObject.AddComponent<GTRearMirror>();mirror.mirror=car.GetComponentsInChildren<Renderer>().FirstOrDefault(r=>r.name=="Rear view reflection");
 foreach(var t in car.GetComponentsInChildren<Transform>())t.gameObject.layer=8;
 var fill=new GameObject("Cabin reflected light");fill.transform.SetParent(car.transform,false);fill.transform.localPosition=new Vector3(0,1.17f,-.42f);var light=fill.AddComponent<Light>();light.type=LightType.Point;light.lightUnit=LightUnit.Lumen;light.intensity=1400;light.range=2.5f;light.color=new Color(.72f,.83f,1);fill.AddComponent<HDAdditionalLightData>();
 car.steeringWheel.localPosition+=new Vector3(0,-.04f,0);car.eye.localPosition=new Vector3(-.36f,1.09f,-.65f);car.driverCamera.fieldOfView=64;session.fov=64;
 if(session.atmosphere.sharedProfile.TryGet<Exposure>(out var exposure))exposure.fixedExposure.Override(11.9f);
 if(session.atmosphere.sharedProfile.TryGet<Fog>(out var fog)){fog.meanFreePath.Override(1200);fog.maximumHeight.Override(160);}
 var clouds=session.atmosphere.sharedProfile.Add<VolumetricClouds>(true);clouds.enable.Override(true);clouds.cloudPreset=VolumetricClouds.CloudPresets.Sparse;clouds.bottomAltitude.Override(1900);clouds.altitudeRange.Override(650);
 var probeGO=new GameObject("Sky reflection probe");probeGO.transform.position=new Vector3(0,5,1200);var probe=probeGO.AddComponent<ReflectionProbe>();probe.mode=UnityEngine.Rendering.ReflectionProbeMode.Realtime;probe.refreshMode=UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;probe.resolution=128;probe.size=new Vector3(2000,400,2600);probe.boxProjection=false;
 double spawn=1120;car.transform.SetPositionAndRotation(road.Lane(spawn,1.55f)+Vector3.up*.14f,Quaternion.LookRotation(road.Tangent(spawn)));int n=0;foreach(var t in UnityEngine.Object.FindObjectsByType<GTTraffic>(FindObjectsSortMode.None))t.distance=spawn+420+(n++)*225;
 foreach(var component in session.atmosphere.sharedProfile.components)if(!AssetDatabase.Contains(component))AssetDatabase.AddObjectToAsset(component,session.atmosphere.sharedProfile);EditorUtility.SetDirty(car);EditorUtility.SetDirty(road);EditorUtility.SetDirty(session);EditorUtility.SetDirty(session.atmosphere.sharedProfile);EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("GT_VISUALS_REFINED");
 }
}
}
