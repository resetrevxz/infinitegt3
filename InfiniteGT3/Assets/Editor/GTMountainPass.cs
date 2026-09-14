using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
namespace InfiniteGT {
public static class GTMountainPass {
 static GameObject Model(string file,Transform parent,string name){
  var old=parent.Find(name);if(old)Object.DestroyImmediate(old.gameObject);
  var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/"+file));
  go.name=name;go.transform.SetParent(parent,false);
  foreach(var renderer in go.GetComponentsInChildren<Renderer>())renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>AssetDatabase.LoadAssetAtPath<Material>("Assets/GameData/"+m.name+".mat")??m).ToArray();
  return go;
 }
 [MenuItem("Infinite GT/Apply mountain road pass")]
 public static void Apply(){
  if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop play mode before authoring.");
  AssetDatabase.Refresh();var car=Object.FindFirstObjectByType<GTCar>();var road=Object.FindFirstObjectByType<GTRoad>();var session=Object.FindFirstObjectByType<GTSession>();
  var body=Model("GTBody.fbx",car.transform,"Sculpted GT body");body.transform.localScale=new Vector3(-1,1,1);
  var cockpit=Model("Cockpit.fbx",car.transform,"Driver cockpit");cockpit.transform.localScale=new Vector3(-1,1,1);
  if(car.steeringWheel)Object.DestroyImmediate(car.steeringWheel.gameObject);
  var steering=Model("Steering.fbx",car.transform,"Steering wheel");steering.transform.localPosition=new Vector3(-.36f,.665f,-.075f);steering.transform.localRotation=Quaternion.Euler(-14,0,0);car.steeringWheel=steering.transform;
  car.eye.localPosition=new Vector3(-.36f,1.06f,-.86f);car.driverCamera.transform.localRotation=Quaternion.Euler(3,0,0);car.driverCamera.fieldOfView=60;
  car.driverCamera.GetComponent<HDAdditionalCameraData>().antialiasing=HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
  var mirror=car.GetComponent<GTRearMirror>();mirror.mirror=cockpit.GetComponentsInChildren<Renderer>().FirstOrDefault(r=>r.name=="Rear view reflection");
  foreach(var child in car.GetComponentsInChildren<Transform>())child.gameObject.layer=8;
  var fill=car.transform.Find("Cabin reflected light");if(fill){fill.GetComponent<Light>().intensity=2300;fill.GetComponent<Light>().color=new Color(.83f,.89f,1);}
  var leather=AssetDatabase.LoadAssetAtPath<Material>("Assets/GameData/Alcantara.mat");leather.SetColor("_BaseColor",new Color(.70f,.71f,.73f));EditorUtility.SetDirty(leather);
  road.rock.SetColor("_BaseColor",new Color(.63f,.62f,.57f));road.meadow.SetColor("_BaseColor",new Color(.40f,.46f,.33f));road.shoulder.SetColor("_BaseColor",new Color(.42f,.39f,.32f));
  session.sun.transform.rotation=Quaternion.Euler(27,-48,0);session.sun.color=new Color(1,.94f,.83f);session.sun.intensity=62000;
  var trees=PrefabUtility.LoadPrefabContents("Assets/GameData/Pine.prefab");
  var lodGroup=trees.GetComponent<LODGroup>();var lods=lodGroup.GetLODs();float[] transitions={.38f,.11f,.012f};for(int l=0;l<lods.Length;l++){lods[l].screenRelativeTransitionHeight=transitions[l];foreach(var renderer in lods[l].renderers)renderer.shadowCastingMode=l==2?ShadowCastingMode.Off:ShadowCastingMode.On;}lodGroup.SetLODs(lods);PrefabUtility.SaveAsPrefabAsset(trees,"Assets/GameData/Pine.prefab");PrefabUtility.UnloadPrefabContents(trees);
  var profile=session.atmosphere.sharedProfile;
  if(!profile.TryGet<HDShadowSettings>(out var shadows)){shadows=profile.Add<HDShadowSettings>(true);AssetDatabase.AddObjectToAsset(shadows,profile);}shadows.maxShadowDistance.Override(190);
  if(!profile.TryGet<MotionBlur>(out var blur)){blur=profile.Add<MotionBlur>(true);AssetDatabase.AddObjectToAsset(blur,profile);}blur.intensity.Override(0);
  if(!profile.TryGet<DepthOfField>(out var dof)){dof=profile.Add<DepthOfField>(true);AssetDatabase.AddObjectToAsset(dof,profile);}dof.focusMode.Override(DepthOfFieldMode.Off);
  if(profile.TryGet<Exposure>(out var exposure))exposure.fixedExposure.Override(11.55f);
  if(profile.TryGet<Fog>(out var fog)){fog.meanFreePath.Override(1100);fog.maximumHeight.Override(230);fog.albedo.Override(new Color(.76f,.83f,.90f));}
  if(profile.TryGet<VolumetricClouds>(out var clouds)){clouds.cloudPreset=VolumetricClouds.CloudPresets.Cloudy;clouds.bottomAltitude.Override(1350);clouds.altitudeRange.Override(750);}
  if(profile.TryGet<PhysicallyBasedSky>(out var sky))sky.aerosolDensity.Override(.055f);
  road.guardrail.SetFloat("_DoubleSidedEnable",1);road.guardrail.SetFloat("_CullMode",0);road.guardrail.SetFloat("_CullModeForward",0);road.guardrail.EnableKeyword("_DOUBLESIDED_ON");EditorUtility.SetDirty(road.guardrail);
  double spawn=2250;car.transform.SetPositionAndRotation(road.Lane(spawn,1.55f)+Vector3.up*.14f,Quaternion.LookRotation(road.Tangent(spawn)));
  int i=0;foreach(var traffic in Object.FindObjectsByType<GTTraffic>(FindObjectsSortMode.None))traffic.distance=spawn+360+(i++)*235;
  foreach(var obj in new Object[]{car,road,session,profile,road.rock,road.meadow,road.shoulder})EditorUtility.SetDirty(obj);
  EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("GT_MOUNTAIN_PASS_APPLIED");
 }
}
}
