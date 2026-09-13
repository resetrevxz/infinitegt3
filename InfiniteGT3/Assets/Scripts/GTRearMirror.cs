using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
namespace InfiniteGT {
public class GTRearMirror:MonoBehaviour {
 public Renderer mirror;Camera rear;RenderTexture target;Material material;
 void Start(){if(!mirror)return;var go=new GameObject("Rear mirror camera");go.transform.SetParent(transform,false);go.transform.localPosition=new Vector3(0,1.05f,-2.5f);go.transform.localRotation=Quaternion.Euler(0,180,0);rear=go.AddComponent<Camera>();rear.fieldOfView=65;rear.nearClipPlane=.1f;rear.farClipPlane=600;rear.cullingMask=~(1<<8);target=new RenderTexture(512,160,24,RenderTextureFormat.ARGBHalf);target.Create();rear.targetTexture=target;go.AddComponent<HDAdditionalCameraData>();material=new Material(Shader.Find("HDRP/Unlit"));material.SetColor("_UnlitColor",Color.white);material.SetTexture("_UnlitColorMap",target);material.SetTextureScale("_UnlitColorMap",new Vector2(-1,1));material.SetTextureOffset("_UnlitColorMap",new Vector2(1,0));mirror.material=material;}
 void OnDestroy(){if(target){target.Release();Destroy(target);}if(material)Destroy(material);}
}
}
