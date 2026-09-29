using System;
using System.Collections.Generic;
using UnityEngine;
namespace InfiniteGT {
public class GTRoad : MonoBehaviour {
 public GTEnvironment environment; public GTPOIDirector poiDirector; public GTCar car; public Material asphalt, shoulder, meadow, rock, marking, postWhite, postBlack, guardrail;
 public GameObject treePrefab, fernPrefab, rockPrefab; public double origin; public bool endless=true,calibration; public int rebaseCount, chunksBuilt; public float wetness;
 public Material terrainSurface;
 public const int ChunkLength=160; public const float Width=6.2f;
 readonly Dictionary<int,GameObject> chunks=new Dictionary<int,GameObject>();
 readonly Dictionary<int,GTChunkSurface> surfaces=new Dictionary<int,GTChunkSurface>();
 public int CachedSurfaceCount=>surfaces.Count;
 public long SurfaceCacheHits {get;private set;}
 public long SurfaceCacheMisses {get;private set;}
 readonly Dictionary<(Material material,int cell),List<CombineInstance>> furniture=new Dictionary<(Material,int),List<CombineInstance>>();Mesh furnitureCube;
 public double RouteDistance=>origin+(car?(car.body?car.body.position.z:car.transform.position.z):0);
 public static float Smooth(float t){return t*t*t*(t*(t*6-15)+10);}
 static float Key(int i,int seed,float range){unchecked{uint n=(uint)(i*374761393+seed*668265263);n=(n^(n>>13))*1274126177;n^=n>>16;return (n%10000/9999f*2-1)*range;}}
 // Smooth, bounded centreline: broad sweep, linked bends and restrained vertical crests.
 // Analytic sampling keeps position, tangent and grade continuous at every chunk boundary.
 public Vector3 Sample(double z){
  if(calibration)return new Vector3(0,0,(float)(z-origin));
  double d=z-1120;
  float x=(float)(72*Math.Sin(d/330)+26*Math.Sin(d/137)+10*Math.Sin(d/79));
  float y=(float)(13*Math.Sin(d/480)+4*Math.Sin(d/183));
  return new Vector3(x,y,(float)(z-origin));
 }
 public Vector3 Tangent(double z){return (Sample(z+1)-Sample(z-1)).normalized;}
 public Vector3 Right(double z){return Vector3.Cross(Vector3.up,Tangent(z)).normalized;}
 public Vector3 Lane(double z,float offset){return Sample(z)+Right(z)*offset;}
 public float Woodland(double z){return Mathf.SmoothStep(0,1,(float)(.5+.5*Math.Sin((z-1120)/265)));}
 public float Cutting(double z){return 1-Woodland(z);}
 public float TerrainHeight(double z,float x){
  float a=Mathf.Abs(x), verge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,17,a));
  float n=Mathf.PerlinNoise((float)(z%100000)*.006f+31,a*.024f);
  float near=x<0? (3+Cutting(z)*15)*(1-Mathf.Exp(-Mathf.Max(0,a-5)/18)) : -Mathf.Min(28,Mathf.Max(0,a-9)*.24f)*(1-Woodland(z)*.65f);
  float ridge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(90,740,a))*(95+155*Mathf.PerlinNoise((float)(z%100000)*.0014f+77,a*.002f));
  float result=-.09f+verge*(near+n*2.3f)+ridge;
  return poiDirector?poiDirector.TerrainHeight(z,x,result):result;
 }
 public Vector3 TerrainPoint(double z,float x){
  // Far terrain uses world-aligned sections, avoiding folded meshes on the outside of a bend.
  var offset=Vector3.Lerp(Right(z)*x,Vector3.right*x,Mathf.SmoothStep(0,1,Mathf.InverseLerp(30,150,Mathf.Abs(x))));
  return Sample(z)+offset+Vector3.up*TerrainHeight(z,x);
 }

 public Vector3 SurfacePoint(double z,float x){
  if(Mathf.Abs(x)<3.7f)return Lane(z,x)+Vector3.up*(Mathf.Abs(x)<3.1f?0:-.025f);
  int index=(int)Math.Floor(z/ChunkLength);
  if(surfaces.TryGetValue(index,out var surface)&&surface.Calibration==calibration){SurfaceCacheHits++;return surface.SurfacePoint(z,x,origin);}
  SurfaceCacheMisses++;return SurfacePointUncached(z,x);
 }
 // Analytic fallback for positions outside loaded chunks, and a reference for geometry QA.
 public Vector3 SurfacePointUncached(double z,float x){
  if(Mathf.Abs(x)<3.7f)return Lane(z,x)+Vector3.up*(Mathf.Abs(x)<3.1f?0:-.025f);
  float ax=Mathf.Abs(x);int k=GTChunkSurface.Interval(ax);float left=GTChunkSurface.Lateral(k),right=GTChunkSurface.Lateral(k+1);
  double z0=Math.Floor(z/4)*4;float u=Mathf.InverseLerp(left,right,ax),v=(float)(z-z0)/4;float sign=Mathf.Sign(x);
  var a=TerrainPoint(z0,sign*left);var b=TerrainPoint(z0,sign*right);var c=TerrainPoint(z0+4,sign*left);var d=TerrainPoint(z0+4,sign*right);
  return u+v<=1?a+(b-a)*u+(c-a)*v:d+(c-d)*(1-u)+(b-d)*(1-v);
 }
 void Start(){int c=(int)Math.Floor(RouteDistance/ChunkLength);Create(c);for(int i=c-3;i<=c+10;i++)if(i!=c)Create(i);}
 void Update(){if(!car)return; int current=(int)Math.Floor(RouteDistance/ChunkLength);
   if(endless){for(int i=current-3;i<=current+10;i++){if(!chunks.ContainsKey(i)){Create(i);break;}}
   int remove=int.MinValue;foreach(var c in chunks)if(c.Key<current-4||c.Key>current+12){remove=c.Key;break;}
   if(remove!=int.MinValue){var g=chunks[remove];g.SetActive(false);if(poiDirector)poiDirector.ReleaseChunk(remove);foreach(var f in g.GetComponentsInChildren<MeshFilter>(true))if(f.sharedMesh&&f.sharedMesh.name.StartsWith("RoadGenerated"))Destroy(f.sharedMesh);Destroy(g);chunks.Remove(remove);surfaces.Remove(remove);}}
   if(Mathf.Abs(car.body.position.z)>3000){float shift=Mathf.Floor(car.body.position.z/1000)*1000;origin+=shift;Vector3 delta=new Vector3(0,0,shift);var shifted=car.body.position-delta;car.body.position=shifted;car.transform.position=shifted;foreach(var c in chunks)c.Value.transform.position-=delta;foreach(var traffic in FindObjectsByType<GTTraffic>(FindObjectsSortMode.None))traffic.Rebase(delta);rebaseCount++;Physics.SyncTransforms();}
 }
 public void ResetCar(){double z=RouteDistance;var p=Lane(z,1.55f);car.body.position=p+Vector3.up*.55f;car.body.rotation=Quaternion.LookRotation(Tangent(z));car.body.linearVelocity=Vector3.zero;car.body.angularVelocity=Vector3.zero;car.gear=1;car.rpm=1000;Physics.SyncTransforms();}
 public void RefreshPOI(){if(!poiDirector)return;foreach(var chunk in chunks)poiDirector.DecorateChunk(chunk.Value.transform,chunk.Key);}
 // Review-only path: existing streamed terrain/scenery must be regenerated when
 // a POI is forced into chunks that were already built as normal road.
 public void RebuildPOIChunks(double from,double to){
  int first=(int)Math.Floor(from/ChunkLength),last=(int)Math.Floor(to/ChunkLength);
  for(int i=first;i<=last;i++)if(chunks.TryGetValue(i,out var old)){
   old.SetActive(false);if(poiDirector)poiDirector.ReleaseChunk(i);
   foreach(var filter in old.GetComponentsInChildren<MeshFilter>(true))if(filter.sharedMesh&&filter.sharedMesh.name.StartsWith("RoadGenerated"))Destroy(filter.sharedMesh);
   Destroy(old);chunks.Remove(i);surfaces.Remove(i);Create(i);
  }
 }
 GameObject MeshObject(string name,Transform parent,List<Vector3> v,List<int> tri,List<Vector2> uv,Material mat,bool collider=false){var m=new Mesh{name="RoadGenerated "+name};m.indexFormat=v.Count<=65535?UnityEngine.Rendering.IndexFormat.UInt16:UnityEngine.Rendering.IndexFormat.UInt32;m.SetVertices(v);m.SetTriangles(tri,0);m.SetUVs(0,uv);m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=m;g.AddComponent<MeshRenderer>().sharedMaterial=mat;if(collider)g.AddComponent<MeshCollider>().sharedMesh=m;return g;}
 void Strip(Transform parent,int index,string name,float left,float right,Material material,bool collider,float lift=0){
  var v=new List<Vector3>(82);var t=new List<int>(240);var u=new List<Vector2>(82);double start=(double)index*ChunkLength;var surface=surfaces[index];
  for(int j=0;j<GTChunkSurface.Rows;j++){double z=start+j*GTChunkSurface.Step;var frame=surface.RowFrame(j);for(int k=0;k<2;k++){float x=k==0?left:right;v.Add(frame.Center+frame.Right*x+Vector3.up*lift);u.Add(new Vector2(x/3,(float)(z%9600)/3));}}
  GTMeshTopology.AddGrid(t,1,GTChunkSurface.Segments);MeshObject(name,parent,v,t,u,material,collider);
 }
 Color GroundBlend(double z,float x){
  float noise=Mathf.PerlinNoise((float)(z%100000)*.037f+17,x*.059f+91);float macro=Mathf.PerlinNoise((float)(z%100000)*.008f+57,x*.016f+13);float edge=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.7f,7.6f,Mathf.Abs(x)));float slope=Mathf.Abs(TerrainHeight(z,x+.5f)-TerrainHeight(z,x-.5f));float stone=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.9f,slope))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(7,16,Mathf.Abs(x)));float litter=Mathf.Clamp01(edge*.92f+Mathf.SmoothStep(0,.60f,Mathf.InverseLerp(.45f,.8f,noise))+.20f*(1-macro));return new Color(litter,stone,0,1);
 }
 void Create(int index){if(poiDirector)poiDirector.EnsurePlannedThrough((index+1d)*ChunkLength);var root=new GameObject("Route "+index);root.transform.SetParent(transform,false);chunks[index]=root;chunksBuilt++;
  var surfaceGrid=new GTChunkSurface(this,index,terrainSurface?GroundBlend:(Func<double,float,Color>)null);surfaces.Add(index,surfaceGrid);
  Strip(root.transform,index,"Asphalt",-3.1f,3.1f,asphalt,true);
  Strip(root.transform,index,"Gravel west",-3.7f,-3.1f,shoulder,true,-.025f);Strip(root.transform,index,"Gravel east",3.1f,3.7f,shoulder,true,-.025f);
  Strip(root.transform,index,"Edge west",-2.96f,-2.86f,marking,false,.012f);Strip(root.transform,index,"Edge east",2.86f,2.96f,marking,false,.012f);
  var v=new List<Vector3>(80);var t=new List<int>(120);var uv=new List<Vector2>(80);double start=(double)index*ChunkLength;
  for(int j=0;j<20;j++){double z=start+j*8;int a=v.Count;foreach(var p in new[]{new Vector2(-.05f,0),new Vector2(-.05f,3),new Vector2(.05f,0),new Vector2(.05f,3)}){v.Add(Lane(z+p.y,p.x)+Vector3.up*.013f);uv.Add(p);}GTMeshTopology.AddQuad(t,a,a+1,a+2,a+3);}
  MeshObject("Centre dashes",root.transform,v,t,uv,marking);
  for(int side=-1;side<=1;side+=2){
   // Topology, sampled positions and material/biome selection are independent.
   for(int band=0;band<3;band++){
    int first=band==0?0:band==1?3:8,last=band==0?3:band==1?8:GTChunkSurface.Columns-1;
    int nx=last-first,vertexCount=GTChunkSurface.Rows*(nx+1);v=new List<Vector3>(vertexCount);t=new List<int>(nx*GTChunkSurface.Segments*6);uv=new List<Vector2>(vertexCount);var colors=terrainSurface?new List<Color>(vertexCount):null;
    for(int j=0;j<GTChunkSurface.Rows;j++)for(int k=first;k<=last;k++){v.Add(surfaceGrid.Point(j,side,k));uv.Add(surfaceGrid.UV(j,side,k));if(colors!=null)colors.Add(surfaceGrid.Blend(j,side,k));}
    GTMeshTopology.AddGrid(t,nx,GTChunkSurface.Segments,side<0);
    Material surface=band==0?shoulder:band==1&&side<0&&Cutting(start+80)>.5f?rock:meadow;
    var terrain=MeshObject(band==0?"Leaf litter verge":band==1?"Mountain cutting":"Valley and ridge",root.transform,v,t,uv,terrainSurface?terrainSurface:surface,true);
    if(colors!=null)terrain.GetComponent<MeshFilter>().sharedMesh.SetColors(colors);
   }
  }
  if(environment)environment.Queue(root.transform,index);else {
  var rng=new System.Random(unchecked(index*7193+531));
  for(int j=0;j<116;j++){
   double z=start+rng.NextDouble()*ChunkLength;int side=j%2==0?-1:1;float woods=Woodland(z);
   float x=side*(7+Mathf.Pow((float)rng.NextDouble(),1.65f)*100);
   if(side>0&&woods<.35f&&Mathf.Abs(x)>16&&Mathf.Abs(x)<75)continue;
   if(side<0&&Cutting(z)>.6f&&Mathf.Abs(x)<25)continue;
   if(treePrefab){var tree=Instantiate(treePrefab,root.transform);tree.name="Pine grove";
    tree.transform.position=TerrainPoint(z,x);tree.transform.rotation=Quaternion.Euler(0,(float)rng.NextDouble()*360,0);
    // Trees cluster into enclosed woodland, then recede to reveal the valley.
    float scale=Mathf.Lerp(.65f,1.14f,(float)rng.NextDouble());tree.transform.localScale=new Vector3(scale*Mathf.Lerp(.95f,1.2f,woods),scale,scale);
   }
  }
  Scatter(root.transform,index,fernPrefab,200,4.7f,12,.45f,1.3f,912);
  Scatter(root.transform,index,rockPrefab,14,5.4f,34,.12f,.48f,223);
  if(Cutting(start+80)>.5f)Scatter(root.transform,index,rockPrefab,13,8,17,.8f,1.85f,762,-1);
  }
  for(int j=0;j<4;j++)for(int side=-1;side<=1;side+=2){
   double z=start+j*40;if(poiDirector&&poiDirector.SceneryClearance(z,side*3.8f)>.5f)continue;var p=Lane(z,side*3.8f);var q=Quaternion.LookRotation(Tangent(z));
   Prop(root.transform,"Delineator",p+Vector3.up*.48f,new Vector3(.10f,.96f,.10f),postWhite,q);
   Prop(root.transform,"Black reflector panel",p+Vector3.up*.80f,new Vector3(.106f,.21f,.106f),postBlack,q);
   Prop(root.transform,"Reflective insert",p+Vector3.up*.81f-Tangent(z)*.055f,new Vector3(.046f,.075f,.008f),marking,q);
  }
  // Continuous valley-side crash barrier follows the route and has actual contact geometry.
  Rail(root.transform,start,1);
  if(Cutting(start+80)>.55f)Rail(root.transform,start,-1);
  for(int j=0;j<4;j++){
   double z=start+j*40;float curve=Vector3.SignedAngle(Tangent(z-15),Tangent(z+15),Vector3.up);
   if(Mathf.Abs(curve)>4.3f&&(!poiDirector||poiDirector.SceneryClearance(z,4.3f)<.5f))Chevron(root.transform,z,curve>0?-1:1,curve>0);
  }
  // Keep every box and collider, but submit repeated road furniture in small cells.
  foreach(var pair in furniture){var mesh=new Mesh{name="RoadGenerated road furniture"};mesh.CombineMeshes(pair.Value.ToArray(),true,true);var go=new GameObject("Road furniture cell "+pair.Key.cell);go.transform.SetParent(root.transform,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=pair.Key.material;}furniture.Clear();
  if(poiDirector)poiDirector.DecorateChunk(root.transform,index);
 }
 void Rail(Transform parent,double start,int side){
  var v=new List<Vector3>();var tri=new List<int>();var uv=new List<Vector2>();
  // Corrugated W profile, bevelled top edge and narrow steel posts instead of a solid box.
  float[] y={.48f,.53f,.60f,.67f,.73f};float[] depth={0,.055f,0,.055f,0};
  for(int i=0;i<=40;i++){
   double z=start+i*4;var p=Lane(z,side*3.95f);
   for(int k=0;k<5;k++){v.Add(p+Vector3.up*y[k]+Right(z)*(side*depth[k]));uv.Add(new Vector2((float)(z%1600),k*.1f));
    if(i<40&&k<4&&(!poiDirector||poiDirector.SceneryClearance(z,side*3.95f)<.5f)){int a=i*5+k;if(side>0)GTMeshTopology.AddQuad(tri,a,a+5,a+1,a+6);else {GTMeshTopology.AddTriangle(tri,a+1,a+5,a);GTMeshTopology.AddTriangle(tri,a+6,a+5,a+1);}}}
   if(i%2==0&&(!poiDirector||poiDirector.SceneryClearance(z,side*3.95f)<.5f))Prop(parent,"Galvanized rail post",p+Vector3.up*.37f,new Vector3(.07f,.8f,.09f),guardrail,Quaternion.LookRotation(Tangent(z)));
  }
  if(tri.Count>0)MeshObject("W beam crash barrier",parent,v,tri,uv,guardrail,true);
 }
 void Chevron(Transform parent,double z,int side,bool right){
  var p=Lane(z,side*4.35f)+Vector3.up*1.25f;var q=Quaternion.LookRotation(Tangent(z));
  Prop(parent,"Bend sign post",p-Vector3.up*.65f,new Vector3(.065f,1.3f,.065f),guardrail,q);
  Prop(parent,"Bend marker",p,new Vector3(.66f,.48f,.045f),postWhite,q);
  var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();float s=right?1:-1;
  Vector2[] points={new Vector2(-.18f,.20f),new Vector2(.02f,.20f),new Vector2(.22f,0),new Vector2(.02f,-.20f),new Vector2(-.18f,-.20f),new Vector2(.02f,0)};
  foreach(var pt in points){v.Add(p+q*new Vector3(pt.x*s,pt.y,-.025f));uv.Add(pt);}
  t.AddRange(right?new[]{0,1,5,1,2,5,2,3,5,3,4,5}:new[]{5,1,0,5,2,1,5,3,2,5,4,3});
  MeshObject("Reflective bend chevron",parent,v,t,uv,postBlack);
 }
 void Scatter(Transform parent,int index,GameObject prefab,int count,float near,float extent,float min,float max,int seed,int sideOnly=0){
  if(!prefab)return;var random=new System.Random(unchecked(index*9187+seed));var filters=prefab.GetComponentsInChildren<MeshFilter>();var groups=new Dictionary<Material,List<CombineInstance>>();
  for(int i=0;i<count;i++){double z=index*ChunkLength+random.NextDouble()*ChunkLength;float x=(sideOnly!=0?sideOnly:i%2==0?-1:1)*(near+Mathf.Pow((float)random.NextDouble(),1.7f)*extent);float scale=Mathf.Lerp(min,max,(float)random.NextDouble());var trs=Matrix4x4.TRS(TerrainPoint(z,x),Quaternion.Euler(0,(float)random.NextDouble()*360,0),Vector3.one*scale);
   foreach(var filter in filters){var materials=filter.GetComponent<Renderer>().sharedMaterials;for(int sub=0;sub<filter.sharedMesh.subMeshCount;sub++){var material=materials[Mathf.Min(sub,materials.Length-1)];if(!groups.ContainsKey(material))groups[material]=new List<CombineInstance>();groups[material].Add(new CombineInstance{mesh=filter.sharedMesh,subMeshIndex=sub,transform=trs*filter.transform.localToWorldMatrix});}}
  }
  foreach(var group in groups){var mesh=new Mesh{name="RoadGenerated understory",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.CombineMeshes(group.Value.ToArray(),true,true);var go=new GameObject("Forest understory");go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=group.Key;}
 }
 void Prop(Transform parent,string n,Vector3 p,Vector3 scale,Material mat,Quaternion rot){
  if(!furnitureCube){var source=GameObject.CreatePrimitive(PrimitiveType.Cube);furnitureCube=source.GetComponent<MeshFilter>().sharedMesh;source.SetActive(false);Destroy(source);}
  var g=new GameObject(n);g.transform.SetParent(parent);g.transform.SetPositionAndRotation(p,rot);g.transform.localScale=scale;g.AddComponent<BoxCollider>();
  var key=(mat,Mathf.FloorToInt(p.z/40));if(!furniture.TryGetValue(key,out var instances)){instances=new List<CombineInstance>();furniture.Add(key,instances);}instances.Add(new CombineInstance{mesh=furnitureCube,transform=parent.worldToLocalMatrix*g.transform.localToWorldMatrix});
 }
}
}

