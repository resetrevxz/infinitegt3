using System.Collections.Generic;
using Unity.Collections;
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
 public void Initialize(Mesh m,List<Stem> instances,List<float> influence,List<Vector3> positions){
  mesh=m;surface=GetComponent<Renderer>();bounds=m.bounds;bounds.Expand(3);mesh.bounds=bounds;
  if(positions.Count==0||m.vertexCount==0){surface.enabled=false;enabled=false;return;}
  gpu=windCompute&&SystemInfo.supportsComputeShaders;
  if(gpu){
   mesh.vertexBufferTarget|=GraphicsBuffer.Target.Raw;int stream=mesh.GetVertexAttributeStream(VertexAttribute.Position);stride=mesh.GetVertexBufferStride(stream);offset=mesh.GetVertexAttributeOffset(VertexAttribute.Position);vertices=mesh.GetVertexBuffer(stream);
   // Upload from temporary native storage rather than allocating five managed
   // arrays (including a mesh readback) for every streamed patch.
   var data=new NativeArray<Vector4>(positions.Count,Allocator.TempJob,NativeArrayOptions.UninitializedMemory);
   var phases=default(NativeArray<float>);
   try {
    phases=new NativeArray<float>(positions.Count,Allocator.TempJob,NativeArrayOptions.UninitializedMemory);
    foreach(var stem in instances)for(int i=stem.start;i<stem.start+stem.count;i++){var p=positions[i];data[i]=new Vector4(p.x,p.y,p.z,influence[i]);phases[i]=stem.phase;}
    restBuffer=new GraphicsBuffer(GraphicsBuffer.Target.Structured,positions.Count,16);phaseBuffer=new GraphicsBuffer(GraphicsBuffer.Target.Structured,positions.Count,4);restBuffer.SetData(data);phaseBuffer.SetData(phases);
   }finally{data.Dispose();if(phases.IsCreated)phases.Dispose();}
   kernel=windCompute.FindKernel("BendVegetation");
  }else{rest=positions.ToArray();weights=influence.ToArray();stems=instances.ToArray();mesh.MarkDynamic();deformed=new Vector3[rest.Length];}
 }
 void LateUpdate(){
  if(!mesh||!car||!weather)return;bool visible=(transform.TransformPoint(bounds.center)-car.transform.position).sqrMagnitude<drawDistance*drawDistance;if(surface.enabled!=visible)surface.enabled=visible;if(!visible||Time.timeScale==0)return;
  var direction=transform.InverseTransformDirection(weather.WindDirection);
  if(gpu){if(vertices==null||restBuffer==null||phaseBuffer==null||!vertices.IsValid()||!restBuffer.IsValid()||!phaseBuffer.IsValid())return;windCompute.SetBuffer(kernel,"_Positions",vertices);windCompute.SetBuffer(kernel,"_Rest",restBuffer);windCompute.SetBuffer(kernel,"_Phase",phaseBuffer);windCompute.SetInt("_Count",mesh.vertexCount);windCompute.SetInt("_Stride",stride);windCompute.SetInt("_PositionOffset",offset);windCompute.SetFloat("_TimeNow",Time.time);windCompute.SetFloat("_Speed",weather.WindSpeed);windCompute.SetFloat("_Flex",flexibility);windCompute.SetVector("_Direction",direction);windCompute.Dispatch(kernel,(mesh.vertexCount+63)/64,1,1);return;}
  float amplitude=flexibility*Mathf.Clamp01(weather.WindSpeed/12);float time=Time.time;foreach(var stem in stems){float wave=(.60f+Mathf.Sin(time*(1.35f+weather.WindSpeed*.045f)+stem.phase)*.27f+Mathf.Sin(time*2.7f+stem.phase*1.7f)*.13f)*amplitude;for(int i=stem.start;i<stem.start+stem.count;i++){float bend=weights[i]*wave;deformed[i]=rest[i]+direction*bend-Vector3.up*(bend*bend*.18f);}}mesh.vertices=deformed;
 }
 // A readback is used only by explicit QA; gameplay never synchronizes with the GPU.
 public Vector3[] ReadPositionsForReview(){if(!gpu)return mesh.vertices;var data=new float[mesh.vertexCount*stride/4];vertices.GetData(data);var result=new Vector3[mesh.vertexCount];for(int i=0;i<result.Length;i++){int p=(i*stride+offset)/4;result[i]=new Vector3(data[p],data[p+1],data[p+2]);}return result;}
 void OnDestroy(){vertices?.Dispose();restBuffer?.Dispose();phaseBuffer?.Dispose();}
}
}
