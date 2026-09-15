using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
namespace InfiniteGT {
// Small cockpit cameras. Their render targets and materials belong to this car instance.
public class GTRearMirror:MonoBehaviour {
 public Renderer mirror;
 readonly List<RenderTexture> targets=new List<RenderTexture>();
 readonly List<Material> materials=new List<Material>();
 void Start(){
  if(mirror)CreateMirror(mirror,"Rear mirror",new Vector3(0,1.05f,-2.5f),180,65,512,160);
  foreach(var surface in GetComponentsInChildren<Renderer>()){
   if(!surface.name.StartsWith("Mirror insert"))continue;
   float side=Mathf.Sign(transform.InverseTransformPoint(surface.bounds.center).x);
   CreateMirror(surface,side<0?"Left door mirror":"Right door mirror",new Vector3(side*1.03f,.84f,.43f),180-side*12,58,256,128);
  }
 }
 void CreateMirror(Renderer surface,string label,Vector3 position,float yaw,float fov,int width,int height){
  var go=new GameObject(label+" camera");go.transform.SetParent(transform,false);go.transform.localPosition=position;go.transform.localRotation=Quaternion.Euler(0,yaw,0);
  var camera=go.AddComponent<Camera>();camera.fieldOfView=fov;camera.nearClipPlane=.15f;camera.farClipPlane=350;camera.cullingMask=~(1<<8);camera.allowMSAA=false;
  var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGBHalf){name=label+" road view"};target.Create();targets.Add(target);camera.targetTexture=target;
  var hd=go.AddComponent<HDAdditionalCameraData>();hd.antialiasing=HDAdditionalCameraData.AntialiasingMode.None;
  // Mirror pixels do not benefit from full-screen volumetric or screen-space effects.
  // Keep direct shadows, sky, atmospheric scattering and the same exposure as the driver.
  hd.customRenderingSettings=true;
  foreach(var field in new[]{FrameSettingsField.VolumetricClouds,FrameSettingsField.Volumetrics,FrameSettingsField.SSAO,FrameSettingsField.SSR,FrameSettingsField.ContactShadows}){
   hd.renderingPathCustomFrameSettings.SetEnabled(field,false);hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field]=true;
  }
  var material=new Material(Shader.Find("HDRP/Unlit")){name=label+" reflection"};material.SetColor("_UnlitColor",Color.white);material.SetTexture("_UnlitColorMap",target);material.SetTextureScale("_UnlitColorMap",new Vector2(-1,1));material.SetTextureOffset("_UnlitColorMap",new Vector2(1,0));materials.Add(material);surface.material=material;
 }
 void OnDestroy(){foreach(var target in targets){if(target){target.Release();Destroy(target);}}foreach(var material in materials)if(material)Destroy(material);}
}
}
