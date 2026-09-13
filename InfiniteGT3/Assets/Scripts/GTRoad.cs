using System;
using System.Collections.Generic;
using UnityEngine;
namespace InfiniteGT {
public class GTRoad : MonoBehaviour {
 public GTCar car; public Material asphalt, shoulder, meadow, rock, marking, postWhite, postBlack, guardrail;
 public GameObject treePrefab, fernPrefab, rockPrefab; public double origin; public bool endless=true,calibration; public int rebaseCount, chunksBuilt; public float wetness;
 public const int ChunkLength=160; public const float Width=6.2f;
 readonly Dictionary<int,GameObject> chunks=new Dictionary<int,GameObject>();
 public double RouteDistance=>origin+(car?car.transform.position.z:0);
 public static float Smooth(float t){return t*t*t*(t*(t*6-15)+10);}
 static float Key(int i,int seed,float range){unchecked{uint n=(uint)(i*374761393+seed*668265263);n=(n^(n>>13))*1274126177;n^=n>>16;return (n%10000/9999f*2-1)*range;}}
 public Vector3 Sample(double z){if(calibration)return new Vector3(0,0,(float)(z-origin));
   double d=z-900; int i=(int)Math.Floor(d/700);float t=(float)(d/700-i);
   float x=z<900?0:Mathf.Lerp(i<=0?0:Key(i,31,160),Key(i+1,31,160),Smooth(t));
   float y=z<900?0:Mathf.Lerp(i<=0?0:Key(i,83,9),Key(i+1,83,9),Smooth(t));
   return new Vector3(x,y,(float)(z-origin));
 }
 public Vector3 Tangent(double z){return (Sample(z+1)-Sample(z-1)).normalized;}
 public Vector3 Right(double z){return Vector3.Cross(Vector3.up,Tangent(z)).normalized;}
 public Vector3 Lane(double z,float offset){return Sample(z)+Right(z)*offset;}
 public float TerrainHeight(double z,float x){float a=Mathf.Abs(x);float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(5,65,a));return -.10f+blend*(1+Mathf.PerlinNoise((float)(z%100000)*.0025f,x*.016f+30)*9)+Mathf.Max(0,a-70)*(.07f+.14f*Mathf.PerlinNoise((float)(z%100000)*.0015f,x*.002f+19));}
 void Start(){int c=(int)Math.Floor(RouteDistance/ChunkLength);for(int i=c-3;i<=c+10;i++)Create(i);}
 void Update(){if(!car)return; int current=(int)Math.Floor(RouteDistance/ChunkLength);
   if(endless){for(int i=current-3;i<=current+10;i++){if(!chunks.ContainsKey(i)){Create(i);break;}}
   int remove=int.MinValue;foreach(var c in chunks)if(c.Key<current-4||c.Key>current+12){remove=c.Key;break;}
   if(remove!=int.MinValue){var g=chunks[remove];foreach(var f in g.GetComponentsInChildren<MeshFilter>())if(f.sharedMesh&&f.sharedMesh.name.StartsWith("RoadGenerated"))Destroy(f.sharedMesh);Destroy(g);chunks.Remove(remove);}}
   if(Mathf.Abs(car.transform.position.z)>3000){float shift=Mathf.Floor(car.transform.position.z/1000)*1000;origin+=shift;Vector3 delta=new Vector3(0,0,shift);car.body.position-=delta;foreach(var c in chunks)c.Value.transform.position-=delta;foreach(var traffic in FindObjectsByType<GTTraffic>(FindObjectsSortMode.None))traffic.Rebase(delta);rebaseCount++;Physics.SyncTransforms();}
 }
 public void ResetCar(){double z=RouteDistance;var p=Lane(z,1.55f);car.body.position=p+Vector3.up*.55f;car.body.rotation=Quaternion.LookRotation(Tangent(z));car.body.linearVelocity=Vector3.zero;car.body.angularVelocity=Vector3.zero;car.gear=1;car.rpm=1000;Physics.SyncTransforms();}
 GameObject MeshObject(string name,Transform parent,List<Vector3> v,List<int> tri,List<Vector2> uv,Material mat,bool collider=false){var m=new Mesh{name="RoadGenerated "+name};m.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;m.SetVertices(v);m.SetTriangles(tri,0);m.SetUVs(0,uv);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=m;g.AddComponent<MeshRenderer>().sharedMaterial=mat;if(collider)g.AddComponent<MeshCollider>().sharedMesh=m;return g;}
 void Strip(Transform parent,int index,string name,float left,float right,Material material,bool collider,float lift=0){var v=new List<Vector3>();var t=new List<int>();var u=new List<Vector2>();double start=index*ChunkLength;
  for(int j=0;j<=40;j++){double z=start+j*4;Vector3 c=Sample(z);var r=Right(z);for(int k=0;k<2;k++){float x=k==0?left:right;v.Add(c+r*x+Vector3.up*lift);u.Add(new Vector2(x/3,(float)(z%9600)/3));}if(j<40){int a=j*2;t.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3});}}
  MeshObject(name,parent,v,t,u,material,collider);
 }
 void Create(int index){var root=new GameObject("Route "+index);root.transform.SetParent(transform,false);chunks[index]=root;chunksBuilt++;
  Strip(root.transform,index,"Asphalt",-3.1f,3.1f,asphalt,true);
  Strip(root.transform,index,"Gravel west",-3.7f,-3.1f,shoulder,true,-.025f);Strip(root.transform,index,"Gravel east",3.1f,3.7f,shoulder,true,-.025f);
  Strip(root.transform,index,"Edge west",-2.96f,-2.86f,marking,false,.012f);Strip(root.transform,index,"Edge east",2.86f,2.96f,marking,false,.012f);
  var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();double start=index*ChunkLength;
  for(int j=0;j<20;j++){double z=start+j*8;int a=v.Count;foreach(var p in new[]{new Vector2(-.05f,0),new Vector2(-.05f,3),new Vector2(.05f,0),new Vector2(.05f,3)}){v.Add(Lane(z+p.y,p.x)+Vector3.up*.013f);uv.Add(p);}t.AddRange(new[]{a,a+1,a+2,a+2,a+1,a+3});}
  MeshObject("Centre dashes",root.transform,v,t,uv,marking);
  for(int side=-1;side<=1;side+=2){v=new List<Vector3>();t=new List<int>();uv=new List<Vector2>();const int nx=18,nz=40;
   for(int j=0;j<=nz;j++){double z=start+j*4;for(int k=0;k<=nx;k++){float x=side*(3.7f+k*k*2.8f);v.Add(Lane(z,x)+Vector3.up*TerrainHeight(z,x));uv.Add(new Vector2(x/9,(float)(z%18000)/9));if(j<nz&&k<nx){int a=j*(nx+1)+k;if(side>0)t.AddRange(new[]{a,a+nx+1,a+1,a+1,a+nx+1,a+nx+2});else t.AddRange(new[]{a,a+1,a+nx+1,a+1,a+nx+2,a+nx+1});}}}
   MeshObject("Forest terrain",root.transform,v,t,uv,meadow,true);
  }
  var rng=new System.Random(unchecked(index*7193+531));
  for(int j=0;j<82;j++){double z=start+rng.NextDouble()*ChunkLength;int side=j%2==0?-1:1;float x=side*(6+Mathf.Pow((float)rng.NextDouble(),1.7f)*75);if(treePrefab){var tree=Instantiate(treePrefab,root.transform);tree.name="Pine";tree.transform.position=Lane(z,x)+Vector3.up*TerrainHeight(z,x);tree.transform.rotation=Quaternion.Euler(0,(float)rng.NextDouble()*360,0);tree.transform.localScale=Vector3.one*Mathf.Lerp(.55f,.95f,(float)rng.NextDouble());}}
  Scatter(root.transform,index,fernPrefab,230,4.25f,16,1.2f,3.4f,912);
  Scatter(root.transform,index,rockPrefab,8,6.2f,30,.15f,.55f,223);
  for(int j=0;j<4;j++)for(int s=-1;s<=1;s+=2){double z=start+j*40;var p=Lane(z,s*3.75f);var q=Quaternion.LookRotation(Tangent(z));Prop(root.transform,"Reflector",p+Vector3.up*.48f,new Vector3(.12f,.96f,.10f),postWhite,q);Prop(root.transform,"Reflector cap",p+Vector3.up*.80f,new Vector3(.125f,.17f,.11f),postBlack,q);}
  // Steel rail on the outside verge, with regular support posts and continuous rails.
  if(index%7==3||index%7==4){for(int j=0;j<20;j++){double z=start+j*8;var a=Lane(z,-3.65f)+Vector3.up*.64f;var b=Lane(z+8,-3.65f)+Vector3.up*.64f;Prop(root.transform,"Guardrail",(a+b)*.5f,new Vector3(.10f,.22f,(b-a).magnitude+.025f),guardrail,Quaternion.LookRotation(b-a));Prop(root.transform,"Rail support",a-Vector3.up*.24f,new Vector3(.08f,.8f,.10f),guardrail,Quaternion.identity);}}
 }
 void Scatter(Transform parent,int index,GameObject prefab,int count,float near,float extent,float min,float max,int seed){
  if(!prefab)return;var random=new System.Random(unchecked(index*9187+seed));var filters=prefab.GetComponentsInChildren<MeshFilter>();var groups=new Dictionary<Material,List<CombineInstance>>();
  for(int i=0;i<count;i++){double z=index*ChunkLength+random.NextDouble()*ChunkLength;float x=(i%2==0?-1:1)*(near+Mathf.Pow((float)random.NextDouble(),1.7f)*extent);float scale=Mathf.Lerp(min,max,(float)random.NextDouble());var trs=Matrix4x4.TRS(Lane(z,x)+Vector3.up*TerrainHeight(z,x),Quaternion.Euler(0,(float)random.NextDouble()*360,0),Vector3.one*scale);
   foreach(var filter in filters){var materials=filter.GetComponent<Renderer>().sharedMaterials;for(int sub=0;sub<filter.sharedMesh.subMeshCount;sub++){var material=materials[Mathf.Min(sub,materials.Length-1)];if(!groups.ContainsKey(material))groups[material]=new List<CombineInstance>();groups[material].Add(new CombineInstance{mesh=filter.sharedMesh,subMeshIndex=sub,transform=trs*filter.transform.localToWorldMatrix});}}
  }
  foreach(var group in groups){var mesh=new Mesh{name="RoadGenerated understory",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(group.Value.ToArray(),true,true);var go=new GameObject("Forest understory");go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=group.Key;}
 }
 static void Prop(Transform parent,string n,Vector3 p,Vector3 scale,Material mat,Quaternion rot){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=n;g.transform.SetParent(parent);g.transform.SetPositionAndRotation(p,rot);g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;Destroy(g.GetComponent<Collider>());}
}
}

