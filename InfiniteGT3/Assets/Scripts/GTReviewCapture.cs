using System.IO;
using System.Collections;
using UnityEngine;
namespace InfiniteGT {
// Explicit offscreen rendering keeps graphics QA meaningful even when the OS window is hidden.
// This helper is only instantiated by command-line QA modes, never during normal driving.
public class GTReviewCapture:MonoBehaviour {
 public bool continuous=true;readonly System.Collections.Generic.List<string> requested=new System.Collections.Generic.List<string>();
 public void RequestSave(string path){requested.Add(path);}
 public Camera cameraToRender; public int renderedFrames; public float renderSeconds;
 RenderTexture target;
 void Awake(){target=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);target.Create();}
 IEnumerator Start(){
  // World-space UI batches are finalized after LateUpdate. Rendering earlier can
  // pair the current car pose with stale Canvas matrices and hide moving gauges.
  var endOfFrame=new WaitForEndOfFrame();
  while(true){yield return endOfFrame;if(continuous||requested.Count>0){RenderFrame();foreach(var path in requested)Save(path);requested.Clear();}}
 }
 void RenderFrame(){if(!cameraToRender)return;Canvas.ForceUpdateCanvases();foreach(var other in Camera.allCameras)if(other!=cameraToRender&&other.targetTexture)other.Render();var previous=cameraToRender.targetTexture;cameraToRender.targetTexture=target;cameraToRender.Render();cameraToRender.targetTexture=previous;renderedFrames++;renderSeconds+=Time.unscaledDeltaTime;}
 public void Save(string path){var previous=RenderTexture.active;RenderTexture.active=target;var texture=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());Destroy(texture);RenderTexture.active=previous;}
 void OnDestroy(){if(target){target.Release();Destroy(target);}}
}
}
