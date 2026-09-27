using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object=UnityEngine.Object;
namespace InfiniteGT {
public static class GTEnvironmentAuthoring {
 const string Art="Assets/Art/Environment/",Data="Assets/GameData/Environment/";
 static Texture2D Tex(string name,bool normal=false,bool linear=false){string path=Art+name+".png";var imp=AssetImporter.GetAtPath(path) as TextureImporter;if(!imp)return null;imp.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;imp.sRGBTexture=!linear&&!normal;imp.alphaIsTransparency=!linear&&!normal;imp.alphaSource=TextureImporterAlphaSource.FromInput;imp.anisoLevel=8;imp.maxTextureSize=1024;imp.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);}
 static Material Mat(string name,string texture,bool alpha=false){string path=Data+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",Color.white);m.SetFloat("_Smoothness",.25f);m.enableInstancing=true;
  m.SetTexture("_BaseColorMap",Tex(texture+"_color")??Tex(texture));m.SetTexture("_NormalMap",Tex(texture+"_normal",true));m.SetTexture("_MaskMap",Tex(texture+"_mask",false,true));m.SetFloat("_SmoothnessRemapMax",.45f);
  m.SetFloat("_AlphaCutoffEnable",alpha?1:0);m.SetFloat("_AlphaCutoff",.32f);m.SetFloat("_DoubleSidedEnable",alpha?1:0);m.SetFloat("_DoubleSidedNormalMode",1);HDMaterial.ValidateMaterial(m);EditorUtility.SetDirty(m);return m;
 }
 static string TextureName(string material){switch(material){case "fir_tree_01_dead_branches":return "fir_tree_01_bark";case "tree_small_02_branches":return "tree_small_02_branch";case "tree_small_02_trunk":return "tree_small_02";case "wild_rooibos_bush_twigs":case "wild_rooibos_bush_leaves":return "wild_rooibos_bush";default:return material;}}
 static GameObject Prefab(string name,bool tree=false,bool rock=false){
  string path=Art+name+".fbx";var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.isReadable=true;importer.importCameras=false;importer.importLights=false;importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;importer.SaveAndReimport();
  var root=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));root.name=name+" geometry";PrefabUtility.UnpackPrefabInstance(root,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);foreach(var old in root.GetComponentsInChildren<LODGroup>())Object.DestroyImmediate(old);var wrapper=new GameObject(name);root.transform.SetParent(wrapper.transform,false);root=wrapper;
  foreach(var renderer in root.GetComponentsInChildren<Renderer>()){renderer.sharedMaterials=renderer.sharedMaterials.Select(m=>{string n=m.name;string tex=TextureName(n);bool alpha=n.Contains("twig")&&!n.Contains("twigs")||n.Contains("leaves")||n.Contains("grass")||n=="wild_rooibos_bush";var mat=Mat(n,tex,alpha);if(n.Contains("wild_rooibos")&&n.Contains("twigs"))mat.SetColor("_BaseColor",new Color(.35f,.29f,.20f));return mat;}).ToArray();}
  var renders=root.GetComponentsInChildren<MeshRenderer>().OrderBy(r=>r.name).ToArray();var group=root.GetComponent<LODGroup>();if(!group)group=root.AddComponent<LODGroup>();var lods=new LOD[renders.Length];for(int i=0;i<renders.Length;i++){lods[i]=new LOD(renders.Length==1?.008f:i==0?(tree?.23f:.10f):i==1&&renders.Length==3?.075f:.009f,new Renderer[]{renders[i]});renders[i].shadowCastingMode=i==0?ShadowCastingMode.On:ShadowCastingMode.Off;}group.SetLODs(lods);group.RecalculateBounds();
  var bounds=renders[0].bounds;
  if(tree){var collider=root.AddComponent<CapsuleCollider>();collider.radius=name=="Broadleaf"?.19f:.32f;collider.height=name=="Broadleaf"?3.4f:bounds.size.y*.85f;collider.center=new Vector3(0,collider.height*.5f,0);}
  if(rock){var collider=renders[renders.Length-1].gameObject.AddComponent<MeshCollider>();collider.sharedMesh=renders[renders.Length-1].GetComponent<MeshFilter>().sharedMesh;collider.convex=true;}
  var result=PrefabUtility.SaveAsPrefabAsset(root,Data+name+".prefab");Object.DestroyImmediate(root);return result;
 }
 [MenuItem("Infinite GT/Apply living environment")]
 public static void Apply(){
  if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before authoring.");
  foreach(var id in AssetDatabase.FindAssets("t:HDRenderPipelineAsset",new[]{"Assets"})){var pipeline=AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(id));var settings=pipeline.currentPlatformRenderPipelineSettings;settings.gpuResidentDrawerSettings.enableOcclusionCullingInCameras=true;pipeline.currentPlatformRenderPipelineSettings=settings;EditorUtility.SetDirty(pipeline);}
  Directory.CreateDirectory(Data);AssetDatabase.Refresh();var session=Object.FindFirstObjectByType<GTSession>();var road=session.road;
  var weather=session.GetComponent<GTWeather>();if(!weather)weather=session.gameObject.AddComponent<GTWeather>();session.weather=weather;weather.session=session;
  var environment=road.GetComponent<GTEnvironment>();if(!environment)environment=road.gameObject.AddComponent<GTEnvironment>();road.environment=environment;environment.road=road;environment.weather=weather;environment.windCompute=AssetDatabase.LoadAssetAtPath<ComputeShader>("Assets/Shaders/VegetationWind.compute");
  var pine=Object.Instantiate(road.treePrefab);pine.name="Pine";if(!pine.GetComponent<Collider>()){var c=pine.AddComponent<CapsuleCollider>();c.radius=.34f;c.height=13;c.center=Vector3.up*6.5f;}var pineAsset=PrefabUtility.SaveAsPrefabAsset(pine,Data+"Pine.prefab");Object.DestroyImmediate(pine);
  environment.trees=new[]{pineAsset,Prefab("Fir",true),Prefab("Broadleaf",true)};
  environment.rocks=new[]{Prefab("Granite",false,true),Prefab("MossBoulderA",false,true),Prefab("MossBoulderB",false,true),Prefab("MossBoulderC",false,true)};
  environment.shrub=Prefab("Shrub");environment.shortGrass=Prefab("GrassShort");environment.tallGrass=Prefab("GrassTall");environment.fern=road.fernPrefab;
  environment.dryGrassMaterial=Mat("Dry grass blades","grass_medium_01_dry",true);environment.dryGrassMaterial.CopyPropertiesFromMaterial(AssetDatabase.LoadAssetAtPath<Material>(Data+"grass_medium_01.mat"));environment.dryGrassMaterial.SetColor("_BaseColor",new Color(.72f,.61f,.34f));
  weather.groundMaterials=new[]{Mat("Exposed soil","Soil_patch",true),Mat("Moss carpet","Moss_patch",true),Mat("Gravel fragments","Gravel_patch",true),Mat("Dead grass","DeadGrass_patch",true),Mat("Leaf litter","Litter_patch",true),Mat("Damp root soil","Soil_patch",true)};
  weather.groundMaterials[0].SetColor("_BaseColor",new Color(.36f,.32f,.26f));weather.groundMaterials[1].SetColor("_BaseColor",new Color(.34f,.42f,.23f));weather.groundMaterials[3].SetColor("_BaseColor",new Color(.34f,.31f,.20f));weather.groundMaterials[2].SetColor("_BaseColor",new Color(.38f,.39f,.35f));weather.groundMaterials[4].SetColor("_BaseColor",new Color(.36f,.31f,.23f));weather.groundMaterials[5].SetColor("_BaseColor",new Color(.25f,.29f,.22f));
  weather.wetRoadMaskSource=Mat("Wet road texture","WetRoad");weather.puddleMaterial=Mat("Puddle water","Water_edge");var water=weather.puddleMaterial;water.SetColor("_BaseColor",new Color(.17f,.23f,.26f,0));water.SetTexture("_NormalMap",Tex("Water_normal",true));water.SetFloat("_NormalScale",.3f);water.SetFloat("_Smoothness",.98f);water.SetFloat("_EnableFogOnTransparent",1);water.SetFloat("_BlendMode",0);water.SetFloat("_TransparentZWrite",0);water.SetFloat("_EnableBlendModePreserveSpecularLighting",0);HDMaterial.SetSurfaceType(water,true);HDMaterial.ValidateMaterial(water);
  string boltPath=Data+"Lightning.mat";var bolt=AssetDatabase.LoadAssetAtPath<Material>(boltPath);if(!bolt){bolt=new Material(Shader.Find("HDRP/Unlit"));AssetDatabase.CreateAsset(bolt,boltPath);}bolt.SetColor("_UnlitColor",new Color(.7f,.85f,1));bolt.SetColor("_EmissiveColor",new Color(.7f,.83f,1)*90000);bolt.SetFloat("_EmissiveExposureWeight",1);HDMaterial.ValidateMaterial(bolt);weather.lightningMaterial=bolt;weather.thunder=AssetDatabase.LoadAssetAtPath<AudioClip>(Art+"Thunder.wav");
  var main=session.rain.main;main.maxParticles=2300;main.startColor=new Color(.72f,.81f,.88f,.48f);
  foreach(var obj in new Object[]{session,road,weather,environment,water,bolt,environment.dryGrassMaterial})EditorUtility.SetDirty(obj);foreach(var m in weather.groundMaterials)EditorUtility.SetDirty(m);
  EditorSceneManager.MarkSceneDirty(session.gameObject.scene);EditorSceneManager.SaveScene(session.gameObject.scene);AssetDatabase.SaveAssets();GTEnvironmentPolish.Apply();Debug.Log("GT_LIVING_ENVIRONMENT_APPLIED");
 }
}
}
