using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace InfiniteGT {
// Deforms the same HDRP-lit meshes in place on the GPU. Geometry, shadows,
// density and per-frame motion are preserved without CPU vertex uploads.
public sealed class GTWindPatch : MonoBehaviour {
 public struct Stem {public int start,count;public float phase;}
 public GTWeather weather;public GTCar car;public ComputeShader windCompute;public float flexibility=1,drawDistance=160;
 Mesh mesh;Renderer surface;Vector3[] rest,deformed;float[] weights;Stem[] stems;Bounds bounds;
 GraphicsBuffer vertices,restBuffer,phaseBuffer;int stride,offset,kernel;bool gpu;
 public bool UsesGPU=>gpu;
 public void Initialize(Mesh m,List<Stem> instances,List<float> influence){
  mesh=m;surface=GetComponent<Renderer>();rest=mesh.vertices;weights=influence.ToArray();stems=instances.ToArray();bounds=m.bounds;bounds.Expand(3);mesh.bounds=bounds;
  gpu=windCompute&&SystemInfo.supportsComputeShaders;
  if(gpu){
   mesh.vertexBufferTarget|=GraphicsBuffer.Target.Raw;int stream=mesh.GetVertexAttributeStream(VertexAttribute.Position);stride=mesh.GetVertexBufferStride(stream);offset=mesh.GetVertexAttributeOffset(VertexAttribute.Position);vertices=mesh.GetVertexBuffer(stream);
   var data=new Vector4[rest.Length];var phases=new float[rest.Length];foreach(var stem in stems)for(int i=stem.start;i<stem.start+stem.count;i++){data[i]=new Vector4(rest[i].x,rest[i].y,rest[i].z,weights[i]);phases[i]=stem.phase;}
   restBuffer=new GraphicsBuffer(GraphicsBuffer.Target.Structured,rest.Length,16);phaseBuffer=new GraphicsBuffer(GraphicsBuffer.Target.Structured,rest.Length,4);restBuffer.SetData(data);phaseBuffer.SetData(phases);kernel=windCompute.FindKernel("BendVegetation");
   rest=null;weights=null;stems=null;
  }else{mesh.MarkDynamic();deformed=new Vector3[rest.Length];}
 }
 void LateUpdate(){
  if(!mesh||!car||!weather)return;float distance=Vector3.Distance(transform.TransformPoint(bounds.center),car.transform.position);surface.enabled=distance<drawDistance;if(!surface.enabled||Time.timeScale==0)return;
  var direction=transform.InverseTransformDirection(weather.WindDirection);
  if(gpu){windCompute.SetBuffer(kernel,"_Positions",vertices);windCompute.SetBuffer(kernel,"_Rest",restBuffer);windCompute.SetBuffer(kernel,"_Phase",phaseBuffer);windCompute.SetInt("_Count",mesh.vertexCount);windCompute.SetInt("_Stride",stride);windCompute.SetInt("_PositionOffset",offset);windCompute.SetFloat("_TimeNow",Time.time);windCompute.SetFloat("_Speed",weather.WindSpeed);windCompute.SetFloat("_Flex",flexibility);windCompute.SetVector("_Direction",direction);windCompute.Dispatch(kernel,(mesh.vertexCount+63)/64,1,1);return;}
  float amplitude=flexibility*Mathf.Clamp01(weather.WindSpeed/12);float time=Time.time;foreach(var stem in stems){float wave=(.60f+Mathf.Sin(time*(1.35f+weather.WindSpeed*.045f)+stem.phase)*.27f+Mathf.Sin(time*2.7f+stem.phase*1.7f)*.13f)*amplitude;for(int i=stem.start;i<stem.start+stem.count;i++){float bend=weights[i]*wave;deformed[i]=rest[i]+direction*bend-Vector3.up*(bend*bend*.18f);}}mesh.vertices=deformed;
 }
 // A readback is used only by explicit QA; gameplay never synchronizes with the GPU.
 public Vector3[] ReadPositionsForReview(){if(!gpu)return mesh.vertices;var data=new float[mesh.vertexCount*stride/4];vertices.GetData(data);var result=new Vector3[mesh.vertexCount];for(int i=0;i<result.Length;i++){int p=(i*stride+offset)/4;result[i]=new Vector3(data[p],data[p+1],data[p+2]);}return result;}
 void OnDestroy(){vertices?.Dispose();restBuffer?.Dispose();phaseBuffer?.Dispose();}
}
}
