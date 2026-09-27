using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
namespace InfiniteGT {
// Repeatable art settings; all persistent Unity assets are authored by the Editor.
public static class GTEnvironmentPolish {
 const string Data="Assets/GameData/Environment/";
 [MenuItem("Infinite GT/Polish living environment")]
 public static void Apply(){
  if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play mode before authoring.");
  var session=Object.FindFirstObjectByType<GTSession>();var road=session.road;
  foreach(var prefab in new[]{road.environment.shortGrass,road.environment.tallGrass}){string prefabPath=AssetDatabase.GetAssetPath(prefab);var root=PrefabUtility.LoadPrefabContents(prefabPath);var model=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Environment/"+prefab.name+".fbx");float width=prefab==road.environment.shortGrass?2.2f:1.7f;root.transform.GetChild(0).localScale=Vector3.Scale(model.transform.localScale,new Vector3(width,1.1f,width));PrefabUtility.SaveAsPrefabAsset(root,prefabPath);PrefabUtility.UnloadPrefabContents(root);}
  var profile=AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>("Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/FoliageDiffusionProfile.asset");
  if(!session.atmosphere.sharedProfile.TryGet<DiffusionProfileList>(out var list)){list=session.atmosphere.sharedProfile.Add<DiffusionProfileList>(true);AssetDatabase.AddObjectToAsset(list,session.atmosphere.sharedProfile);}
  var profiles=(list.diffusionProfiles.value??new DiffusionProfileSettings[0]).ToList();if(!profiles.Contains(profile))profiles.Add(profile);list.diffusionProfiles.Override(profiles.ToArray());EditorUtility.SetDirty(list);EditorUtility.SetDirty(session.atmosphere.sharedProfile);

  var foliage=road.environment.trees.Concat(new[]{road.environment.shortGrass,road.environment.tallGrass,road.environment.shrub,road.environment.fern}).SelectMany(p=>p.GetComponentsInChildren<Renderer>()).SelectMany(r=>r.sharedMaterials).Append(road.environment.dryGrassMaterial).Distinct();
  foreach(var mat in foliage){if(!mat||mat.GetFloat("_AlphaCutoffEnable")<.5f)continue;
   mat.SetFloat("_MaterialID",5);mat.SetFloat("_TransmissionEnable",1);mat.SetFloat("_TransmissionMask",.65f);mat.SetFloat("_Thickness",.12f);mat.SetVector("_ThicknessRemap",new Vector4(0,.35f,0,0));HDMaterial.SetDiffusionProfile(mat,profile);
   mat.SetFloat("_DoubleSidedEnable",1);mat.SetFloat("_DoubleSidedNormalMode",1);mat.SetFloat("_NormalScale",.55f);mat.SetFloat("_SmoothnessRemapMax",.32f);mat.enableInstancing=true;
   if(mat!=road.environment.dryGrassMaterial)mat.SetColor("_BaseColor",new Color(.86f,1f,.80f));
   var texture=mat.GetTexture("_BaseColorMap");var importer=AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;if(importer){importer.mipMapsPreserveCoverage=true;importer.alphaTestReferenceValue=mat.GetFloat("_AlphaCutoff");importer.anisoLevel=8;importer.SaveAndReimport();}
   HDMaterial.ValidateMaterial(mat);EditorUtility.SetDirty(mat);
  }
  string path=Data+"Blended foothill ground.mat";var ground=AssetDatabase.LoadAssetAtPath<Material>(path);if(!ground){ground=new Material(Shader.Find("HDRP/LayeredLit"));AssetDatabase.CreateAsset(ground,path);}ground.SetFloat("_LayerCount",3);ground.SetFloat("_VertexColorMode",1);ground.SetTexture("_LayerMaskMap",Texture2D.whiteTexture);ground.enableInstancing=true;
  Material[] sources={road.meadow,road.shoulder,road.rock};Color[] colors={new Color(.53f,.66f,.43f),new Color(.40f,.42f,.34f),new Color(.55f,.57f,.55f)};
  for(int i=0;i<3;i++){var source=sources[i];foreach(string slot in new[]{"_BaseColorMap","_NormalMap","_MaskMap"})ground.SetTexture(slot+i,source.GetTexture(slot));ground.SetColor("_BaseColor"+i,colors[i]);ground.SetFloat("_NormalScale"+i,i==2?.85f:.6f);ground.SetFloat("_Smoothness"+i,.2f);ground.SetFloat("_SmoothnessRemapMax"+i,.35f);ground.SetTextureScale("_BaseColorMap"+i,Vector2.one*(i==0?1.65f:i==1?2f:1f));}
  HDMaterial.ValidateMaterial(ground);EditorUtility.SetDirty(ground);road.terrainSurface=ground;
  session.sun.color=new Color(1,.985f,.94f);session.sun.transform.rotation=Quaternion.Euler(34,312,0);
  EditorUtility.SetDirty(session.sun);EditorUtility.SetDirty(road);EditorSceneManager.MarkSceneDirty(session.gameObject.scene);EditorSceneManager.SaveScene(session.gameObject.scene);AssetDatabase.SaveAssets();Debug.Log("GT_ENVIRONMENT_POLISH_APPLIED");
 }
}
}
