using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
namespace InfiniteGT {
public static class GTRainAuthoring {
 [MenuItem("Infinite GT/Refine rain")]
 public static void Apply(){
  if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play mode before authoring rain.");
  foreach(var id in AssetDatabase.FindAssets("t:HDRenderPipelineAsset",new[]{"Assets"})){
   var pipeline=AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(id));
   var settings=pipeline.currentPlatformRenderPipelineSettings;settings.supportVolumetricClouds=true;pipeline.currentPlatformRenderPipelineSettings=settings;EditorUtility.SetDirty(pipeline);
  }
  const string texturePath="Assets/Art/Textures/rain_drop.png";
  var texture=new Texture2D(32,128,TextureFormat.RGBA32,false);
  for(int y=0;y<128;y++)for(int x=0;x<32;x++){
   float u=(x+.5f)/32*2-1,v=(y+.5f)/128*2-1;
   float alpha=Mathf.Exp(-u*u*12)*Mathf.Pow(Mathf.Clamp01(1-v*v),2);
   texture.SetPixel(x,y,new Color(1,1,1,alpha));
  }
  texture.Apply();File.WriteAllBytes(texturePath,texture.EncodeToPNG());Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(texturePath);
  var importer=(TextureImporter)AssetImporter.GetAtPath(texturePath);importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
  var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/GameData/Rain.mat");
  material.SetColor("_UnlitColor",new Color(0,0,0,.48f));material.SetTexture("_UnlitColorMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
  material.SetColor("_EmissiveColor",new Color(.55f,.59f,.63f));material.SetFloat("_EmissiveExposureWeight",0);material.SetFloat("_BlendMode",0);material.SetFloat("_TransparentZWrite",0);HDMaterial.SetSurfaceType(material,true);HDMaterial.ValidateMaterial(material);
  var rain=Object.FindFirstObjectByType<GTSession>().rain;var main=rain.main;main.startSize=new ParticleSystem.MinMaxCurve(.04f,.065f);main.startLifetime=.85f;main.maxParticles=1800;
  var renderer=rain.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.lengthScale=3;renderer.velocityScale=.012f;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
  EditorUtility.SetDirty(material);EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("GT_RAIN_REFINED");
 }
}
}
