using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace InfiniteGT {
public sealed class GTEnvironment : MonoBehaviour {
 public ComputeShader windCompute; public GTRoad road;public GTWeather weather;
 public GameObject[] trees,rocks;public GameObject shrub,shortGrass,tallGrass,fern;
 public Material dryGrassMaterial;
 sealed class Source {public Vector3[] v,n;public Vector2[] uv;public Vector4[] t;public int[] tris;public Material material;public float height;}
 readonly List<Vector2> rootSites=new List<Vector2>();
 readonly Dictionary<GameObject,Source[]> sourceCache=new Dictionary<GameObject,Source[]>();
 // Compact each submesh and resolve prefab transforms once, not once per plant.
 // Index order and every source vertex attribute remain identical.
 Source[] Read(GameObject prefab){
  if(sourceCache.TryGetValue(prefab,out var cached))return cached;
  var result=new List<Source>();var lod=prefab.GetComponent<LODGroup>();var renderers=lod?lod.GetLODs()[0].renderers:prefab.GetComponentsInChildren<Renderer>();
  foreach(var renderer in renderers){var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;var mesh=filter.sharedMesh;var matrix=prefab.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;var vertices=mesh.vertices;var normals=mesh.normals;var uv=mesh.uv;var tangents=mesh.tangents;var materials=renderer.sharedMaterials;
   for(int sub=0;sub<mesh.subMeshCount;sub++){if(materials.Length==0)continue;var material=materials[Mathf.Min(sub,materials.Length-1)];if(!material)continue;var indices=mesh.GetTriangles(sub);var remap=new Dictionary<int,int>();var v=new List<Vector3>();var n=new List<Vector3>();var u=new List<Vector2>();var t=new List<Vector4>();
    for(int i=0;i<indices.Length;i++){int index=indices[i];if(!remap.TryGetValue(index,out int mapped)){mapped=v.Count;remap.Add(index,mapped);v.Add(matrix.MultiplyPoint3x4(vertices[index]));n.Add(matrix.MultiplyVector(normals[index]).normalized);u.Add(uv.Length>index?uv[index]:Vector2.zero);var tangent=tangents.Length>index?tangents[index]:new Vector4(1,0,0,1);var direction=matrix.MultiplyVector(new Vector3(tangent.x,tangent.y,tangent.z)).normalized;t.Add(new Vector4(direction.x,direction.y,direction.z,tangent.w));}indices[i]=mapped;}
    result.Add(new Source{v=v.ToArray(),n=n.ToArray(),uv=u.ToArray(),t=t.ToArray(),tris=indices,material=material,height=renderer.bounds.size.y});
   }
  }
  cached=result.ToArray();sourceCache.Add(prefab,cached);return cached;
 }
 sealed class Batch {
  public List<Vector3> v=new List<Vector3>(),n=new List<Vector3>();public List<Vector2> uv=new List<Vector2>();public List<Vector4> tangents=new List<Vector4>();public List<int> tris=new List<int>();public List<float> weights=new List<float>();public List<GTWindPatch.Stem> stems=new List<GTWindPatch.Stem>();
 }
 readonly Stack<Batch> scratchBatches=new Stack<Batch>();
 public int ScratchBatchesCreated {get;private set;}
 Batch RentBatch(){if(scratchBatches.Count>0)return scratchBatches.Pop();ScratchBatchesCreated++;return new Batch();}
 void ReturnBatch(Batch b){b.v.Clear();b.n.Clear();b.uv.Clear();b.tangents.Clear();b.tris.Clear();b.weights.Clear();b.stems.Clear();if(scratchBatches.Count<4)scratchBatches.Push(b);}
 static void Capacity<T>(List<T> list,int count){if(list.Capacity<count)list.Capacity=count;}
 static void Reserve(Batch b,int vertices,int indices,int stems){Capacity(b.v,vertices);Capacity(b.n,vertices);Capacity(b.uv,vertices);Capacity(b.tangents,vertices);Capacity(b.tris,indices);Capacity(b.weights,vertices);Capacity(b.stems,stems);}
 float Range(System.Random r,float a,float b)=>Mathf.Lerp(a,b,(float)r.NextDouble());
 readonly List<(Transform root,int index)> pending=new List<(Transform,int)>();
 bool building,initialReady;readonly System.Diagnostics.Stopwatch buildBudget=System.Diagnostics.Stopwatch.StartNew();
 static void BuildImmediately(IEnumerator routine){while(routine.MoveNext())if(routine.Current is IEnumerator child)BuildImmediately(child);}
 public void Queue(Transform root,int index){if(!initialReady){initialReady=true;BuildImmediately(Populate(root,index));return;}pending.Add((root,index));if(!building)StartCoroutine(BuildQueued());}
 IEnumerator BuildQueued(){building=true;while(pending.Count>0){int next=0;double nearest=double.MaxValue;for(int i=0;i<pending.Count;i++){double d=Math.Abs(pending[i].index*GTRoad.ChunkLength+80-road.RouteDistance);if(d<nearest){nearest=d;next=i;}}var job=pending[next];pending.RemoveAt(next);if(job.root){buildBudget.Restart();yield return Populate(job.root,job.index);}}building=false;}
 IEnumerator Populate(Transform root,int index){
  var rng=new System.Random(unchecked(index*9187+291));double start=index*GTRoad.ChunkLength;rootSites.Clear();
  // Woodland pockets, open meadow and rocky cuttings use different species mixes.
  for(int i=0;i<238;i++){
   if(!root)yield break;if(i%12==0&&buildBudget.Elapsed.TotalMilliseconds>3){yield return null;buildBudget.Restart();}
   double z=start+rng.NextDouble()*160;int side=i%2==0?-1:1;float x=side*(6.5f+Mathf.Pow((float)rng.NextDouble(),1.65f)*125);float woods=road.Woodland(z);
   if(road.poiDirector&&road.poiDirector.SceneryClearance(z,x)>.35f)continue;
   if(side>0&&woods<.32f&&Mathf.Abs(x)>18&&Mathf.Abs(x)<85)continue;if(side<0&&road.Cutting(z)>.65f&&Mathf.Abs(x)<23)continue;
   int species=rng.NextDouble()<(side>0?.25:.16)?2:rng.NextDouble()<.53?1:0;var prefab=trees[Mathf.Min(species,trees.Length-1)];if(!prefab)continue;
   if(Mathf.Abs(x)<32)rootSites.Add(new Vector2(x,(float)(z-start)));var tree=Instantiate(prefab,root);tree.name=species==2?"Broadleaf grove":species==1?"Fir grove":"Pine grove";tree.transform.position=road.SurfacePoint(z,x);tree.transform.rotation=Quaternion.Euler(0,Range(rng,0,360),0);float scale=Range(rng,.7f,1.25f);tree.transform.localScale=new Vector3(scale*Range(rng,.8f,1.2f),scale,scale);
  }
  for(int i=0;i<45;i++){
   if(!root)yield break;if(i%8==0&&buildBudget.Elapsed.TotalMilliseconds>3){yield return null;buildBudget.Restart();}
   double z=start+rng.NextDouble()*160;float x=(i%2==0?-1:1)*Range(rng,5.4f,38);if(road.poiDirector&&road.poiDirector.SceneryClearance(z,x)>.35f)continue;var prefab=rocks[rng.Next(rocks.Length)];var rock=Instantiate(prefab,root);rock.name="Collidable roadside rock";rock.transform.position=road.SurfacePoint(z,x)-Vector3.up*.08f;rock.transform.rotation=Quaternion.Euler(Range(rng,-8,8),Range(rng,0,360),Range(rng,-8,8));rock.transform.localScale=Vector3.one*Range(rng,.38f,1.8f);
  }
  if(road.Cutting(start+80)>.5f)for(int i=0;i<10;i++){double z=start+rng.NextDouble()*160;float x=-Range(rng,10,23);if(road.poiDirector&&road.poiDirector.SceneryClearance(z,x)>.35f)continue;var rock=Instantiate(rocks[1+rng.Next(rocks.Length-1)],root);rock.name="Cutting boulder";rock.transform.position=road.SurfacePoint(z,x);rock.transform.rotation=Quaternion.Euler(0,Range(rng,0,360),0);rock.transform.localScale=Vector3.one*Range(rng,2.2f,4);}
  // Small cells bound wind work, draw distance and mesh lifetime during streaming/rebasing.
  for(int cell=0;cell<4;cell++){
   double z=start+cell*40;
   yield return Scatter(root,rng,z,shortGrass,240,4.35f,9,.65f,1.6f,.40f,"Short wind grass",cell%3==0?dryGrassMaterial:null);
   yield return Scatter(root,rng,z,tallGrass,160,5.1f,13,.65f,1.45f,.75f,"Tall wind grass");
   yield return Scatter(root,rng,z,shrub,22,5.6f,22,.7f,1.65f,.15f,"Wind bushes");
   yield return Scatter(root,rng,z,fern,50,5,18,.45f,1.15f,0,"Static ferns");
  }
  if(root)Ground(root,rng,start);
 }
 IEnumerator Scatter(Transform root,System.Random rng,double start,GameObject prefab,int count,float near,float extent,float min,float max,float bend,string name,Material replacement=null){
  if(!prefab||!root)yield break;var groups=new Dictionary<Material,Batch>();var sources=Read(prefab);var batches=new Batch[sources.Length];
  // Resolve each source's destination once. Return scratch lists even if a chunk
  // disappears while this iterator is yielding; uploaded meshes own their data.
  try {
  for(int source=0;source<sources.Length;source++){var data=sources[source];var material=replacement?replacement:data.material;if(!groups.TryGetValue(material,out var batch)){batch=RentBatch();groups.Add(material,batch);}batches[source]=batch;}
  foreach(var pair in groups){int vertices=0,indices=0,stems=0;for(int source=0;source<sources.Length;source++)if(batches[source]==pair.Value){vertices+=sources[source].v.Length*count;indices+=sources[source].tris.Length*count;stems+=count;}Reserve(pair.Value,vertices,indices,stems);}
  for(int instance=0;instance<count;instance++){
   if(!root)yield break;if(instance%24==0&&buildBudget.Elapsed.TotalMilliseconds>3){yield return null;buildBudget.Restart();}
   double z=start+rng.NextDouble()*40;float x=(instance%2==0?-1:1)*(near+Mathf.Pow((float)rng.NextDouble(),1.8f)*extent);if(road.poiDirector&&road.poiDirector.SceneryClearance(z,x)>.35f)continue;float scale=Range(rng,min,max);var pos=road.SurfacePoint(z,x);var matrix=Matrix4x4.TRS(pos,Quaternion.Euler(0,Range(rng,0,360),0),Vector3.one*scale);
   if(name=="Wind bushes"){var hit=new GameObject("Bush woody stem");hit.transform.SetParent(root,false);hit.transform.position=pos+Vector3.up*.20f*scale;var c=hit.AddComponent<CapsuleCollider>();c.radius=.10f*scale;c.height=.4f*scale;}
   var localMatrix=root.worldToLocalMatrix*matrix;for(int source=0;source<sources.Length;source++){var data=sources[source];var batch=batches[source];int first=batch.v.Count;
     for(int index=0;index<data.v.Length;index++){batch.v.Add(localMatrix.MultiplyPoint3x4(data.v[index]));batch.n.Add(matrix.MultiplyVector(data.n[index]).normalized);batch.uv.Add(data.uv[index]);var t=data.t[index];var td=matrix.MultiplyVector(new Vector3(t.x,t.y,t.z)).normalized;batch.tangents.Add(new Vector4(td.x,td.y,td.z,t.w));float height=Mathf.Max(0,data.v[index].y*scale);batch.weights.Add(height*height/Mathf.Max(.2f,data.height*scale));}
     foreach(int index in data.tris)batch.tris.Add(first+index);
     batch.stems.Add(new GTWindPatch.Stem{start=first,count=batch.v.Count-first,phase=(float)(z%10000)*.16f+x*.45f});
   }
  }
  if(!root)yield break;foreach(var pair in groups){var b=pair.Value;var mesh=new Mesh{name="RoadGenerated "+name,indexFormat=b.v.Count<=65535?IndexFormat.UInt16:IndexFormat.UInt32};mesh.SetVertices(b.v);mesh.SetNormals(b.n);mesh.SetTangents(b.tangents);mesh.SetUVs(0,b.uv);mesh.SetTriangles(b.tris,0);mesh.RecalculateBounds();var go=new GameObject(name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=pair.Key;renderer.shadowCastingMode=bend>.2f?ShadowCastingMode.Off:ShadowCastingMode.On;
   if(bend>0){var patch=go.AddComponent<GTWindPatch>();patch.windCompute=windCompute;patch.weather=weather;patch.car=road.car;patch.flexibility=bend;patch.drawDistance=bend>.2f?145:200;patch.Initialize(mesh,b.stems,b.weights,b.v);}
  }
  }finally{foreach(var batch in groups.Values)ReturnBatch(batch);}
 }
 void Ground(Transform root,System.Random rng,double start){
  for(int type=0;type<7;type++){
   var batch=RentBatch();try {int count=type==6?25:22;Capacity(batch.v,count*43);Capacity(batch.uv,count*43);Capacity(batch.tris,count*210);
   for(int i=0;i<count;i++){double z=start+Range(rng,8,152);float x=(i%2==0?-1:1)*Range(rng,type==6?3.3f:4.3f,type==6?6.8f:27);if(type==5&&rootSites.Count>0){var site=rootSites[rng.Next(rootSites.Count)];x=site.x;z=start+site.y;}if(road.poiDirector&&road.poiDirector.SceneryClearance(z,x)>.35f)continue;if(type!=0&&type!=2&&type!=6&&x < -8&&road.Cutting(z)>.55f)continue;float rx=Range(rng,.7f,type==6?1.2f:2.4f),rz=Range(rng,1.2f,type==6?3.2f:4);AddPatch(batch,z,x,rx,rz,type==6?.022f:.018f,rng);}
   for(int vertex=0;vertex<batch.v.Count;vertex++)batch.v[vertex]=root.InverseTransformPoint(batch.v[vertex]);var mesh=new Mesh{name="RoadGenerated ground variation"};mesh.SetVertices(batch.v);mesh.SetTriangles(batch.tris,0);mesh.SetUVs(0,batch.uv);mesh.RecalculateNormals();mesh.RecalculateTangents();var go=new GameObject(type==6?"Rain puddles":"Ground cover "+type);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterial=type==6?weather.RuntimePuddle:weather.GroundMaterial(type);renderer.shadowCastingMode=ShadowCastingMode.Off;
   }finally{ReturnBatch(batch);}
  }
 }
 void AddPatch(Batch b,double z,float x,float rx,float rz,float lift,System.Random rng){
  int first=b.v.Count;b.v.Add(road.SurfacePoint(z,x)+Vector3.up*lift);b.uv.Add(new Vector2(.5f,.5f));
  const int sides=14;
  // Concentric rings conform to the actual terrain triangles, including the cutting.
  for(int ring=1;ring<=3;ring++)for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides;float f=ring/3f*(.82f+.18f*Mathf.Sin(a*3+(float)z*.02f));float dx=Mathf.Cos(a)*rx*f,dz=Mathf.Sin(a)*rz*f;b.v.Add(road.SurfacePoint(z+dz,x+dx)+Vector3.up*lift);b.uv.Add(new Vector2(.5f+dx/rx*.5f,.5f+dz/rz*.5f));}
  for(int i=0;i<sides;i++){int next=(i+1)%sides;GTMeshTopology.AddTriangle(b.tris,first,first+1+next,first+1+i);for(int ring=0;ring<2;ring++){int a=first+1+ring*sides+i,c=first+1+ring*sides+next;GTMeshTopology.AddTriangle(b.tris,a,c,a+sides);GTMeshTopology.AddTriangle(b.tris,c,c+sides,a+sides);}}
 }
}
}

