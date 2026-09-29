using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace InfiniteGT {
// Each pooled instance owns one curved section of a tunnel; every longitudinal
// vertex comes from the same analytic centreline as the asphalt and guardrail.
public sealed class GTMountainTunnelKit : GTPOIKit {
    public Material lining,outerRock,portalStone,lampMaterial,markerMaterial;
    [Min(4)] public float innerRadius=5.5f;
    [Min(1)] public float wallHeight=1.3f;
    [Min(3)] public float sampleStep=4;
    [Min(14)] public float lampSpacing=26;
    [Min(48)] public float realLightSpacing=104;
    [Min(0)] public float lightLumens=900;
    Mesh liningMesh,rockMesh,portalMesh,lampMesh,markerMesh,shoulderMesh,ribMesh;
    MeshCollider liningCollider;
    MeshFilter liningFilter,rockFilter,portalFilter,lampFilter,markerFilter;
    MeshRenderer liningRenderer,rockRenderer,portalRenderer,lampRenderer,markerRenderer;
    MeshRenderer shoulderRenderer,ribRenderer;
    readonly List<Light> lights=new List<Light>();
    readonly List<Vector3> vertices=new List<Vector3>(4096);
    readonly List<int> indices=new List<int>(12000);
    readonly List<Vector2> uvs=new List<Vector2>(4096);
    readonly List<double> rows=new List<double>(64);

    void Awake(){
        liningFilter=Part("Tunnel lining",out liningRenderer,out liningMesh);
        rockFilter=Part("Mountain shell",out rockRenderer,out rockMesh);
        portalFilter=Part("Portal stone",out portalRenderer,out portalMesh);
        lampFilter=Part("Emissive service lamps",out lampRenderer,out lampMesh);
        markerFilter=Part("Wall distance markers",out markerRenderer,out markerMesh);
        Part("Paved service shoulders",out shoulderRenderer,out shoulderMesh);
        Part("Lining expansion ribs",out ribRenderer,out ribMesh);
        liningCollider=liningFilter.gameObject.AddComponent<MeshCollider>();
    }
    MeshFilter Part(string name,out MeshRenderer renderer,out Mesh mesh){
        var child=new GameObject(name);child.transform.SetParent(transform,false);
        var filter=child.AddComponent<MeshFilter>();renderer=child.AddComponent<MeshRenderer>();
        mesh=new Mesh{name="POI "+name};mesh.MarkDynamic();filter.sharedMesh=mesh;
        renderer.shadowCastingMode=ShadowCastingMode.On;
        return filter;
    }
    protected override void Build(GTRoad road,GTPOISpan span,int chunkIndex){
        double start=Math.Max(span.bodyStart,(double)chunkIndex*GTRoad.ChunkLength);
        double end=Math.Min(span.bodyEnd,((double)chunkIndex+1)*GTRoad.ChunkLength);
        bool present=end>start+.01;
        liningRenderer.enabled=rockRenderer.enabled=present;
        portalRenderer.enabled=lampRenderer.enabled=markerRenderer.enabled=present;
        shoulderRenderer.enabled=ribRenderer.enabled=present;
        if(!present){liningCollider.sharedMesh=null;HideLights();return;}
        rows.Clear();rows.Add(start);
        double first=Math.Ceiling(start/sampleStep)*sampleStep;
        for(double z=first;z<end-.01;z+=sampleStep)if(z>start+.01)rows.Add(z);
        rows.Add(end);
        BuildShell(road,innerRadius,wallHeight,liningMesh,true);
        BuildShell(road,innerRadius+2.2f,wallHeight+.35f,rockMesh,false);
        liningRenderer.sharedMaterial=lining;rockRenderer.sharedMaterial=outerRock;
        liningCollider.sharedMesh=null;liningCollider.sharedMesh=liningMesh;
        BuildShoulders(road);BuildRibs(road,span,start,end);
        BuildPortals(road,span,start,end);
        BuildLampsAndMarkers(road,span,start,end);
        PlaceVolume(road,start,end);
    }
    Vector3 Local(Vector3 world)=>transform.InverseTransformPoint(world);
    Vector3 At(GTRoad road,double z,float x,float y)=>Local(road.Lane(z,x)+Vector3.up*y);
    void BuildShell(GTRoad road,float radius,float height,Mesh mesh,bool inner){
        vertices.Clear();indices.Clear();uvs.Clear();
        const int columns=16;
        foreach(double z in rows){
            for(int c=0;c<=columns;c++){
                float t=c/(float)columns;
                float x,y;
                if(c==0){x=-radius;y=0;}
                else if(c==columns){x=radius;y=0;}
                else {float angle=(c-1)/14f*Mathf.PI;x=-radius*Mathf.Cos(angle);y=height+radius*Mathf.Sin(angle);}
                if(!inner){float jagged=Mathf.PerlinNoise((float)(z*.081)+17,c*.37f)*.34f;x+=Mathf.Sign(x)*jagged;y+=jagged;}
                vertices.Add(At(road,z,x,y));uvs.Add(new Vector2(c*.43f,(float)(z*.11)));
            }
        }
        GTMeshTopology.AddGrid(indices,columns,rows.Count-1,inner);
        SetMesh(mesh);
    }
    void SetMesh(Mesh mesh){
        mesh.Clear();mesh.indexFormat=vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16;
        mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.SetUVs(0,uvs);
        mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
    }
    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
        int first=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
        uvs.Add(Vector2.zero);uvs.Add(Vector2.right);uvs.Add(Vector2.up);uvs.Add(Vector2.one);
        GTMeshTopology.AddQuad(indices,first,first+1,first+2,first+3);
    }
    void BuildPortals(GTRoad road,GTPOISpan span,double start,double end){
        vertices.Clear();indices.Clear();uvs.Clear();
        if(Math.Abs(start-span.bodyStart)<.01)Portal(road,start,-1);
        if(Math.Abs(end-span.bodyEnd)<.01)Portal(road,end,1);
        SetMesh(portalMesh);portalRenderer.sharedMaterial=portalStone;
    }
    void BuildShoulders(GTRoad road){
        vertices.Clear();indices.Clear();uvs.Clear();
        for(int row=0;row<rows.Count-1;row++)for(int side=-1;side<=1;side+=2){
            double a=rows[row],b=rows[row+1];float edge=side*3.68f,wall=side*(innerRadius-.03f);
            Quad(At(road,a,edge,.035f),At(road,b,edge,.035f),At(road,a,wall,.035f),At(road,b,wall,.035f));
        }
        SetMesh(shoulderMesh);shoulderRenderer.sharedMaterial=lining;
    }
    void BuildRibs(GTRoad road,GTPOISpan span,double start,double end){
        vertices.Clear();indices.Clear();uvs.Clear();
        int first=(int)Math.Ceiling((start-span.bodyStart)/22);
        for(int i=first;;i++){
            double z=span.bodyStart+i*22;if(z>=end-.01)break;
            double other=Math.Min(z+.22,end);
            for(int side=-1;side<=1;side+=2){float x=side*(innerRadius-.075f);
                Quad(At(road,z,x,.08f),At(road,other,x,.08f),At(road,z,x,wallHeight),At(road,other,x,wallHeight));}
            for(int c=0;c<14;c++){
                float a=c/14f*Mathf.PI,b=(c+1f)/14*Mathf.PI,r=innerRadius-.07f;
                Vector3 aa=At(road,z,-r*Mathf.Cos(a),wallHeight+r*Mathf.Sin(a));
                Vector3 ab=At(road,other,-r*Mathf.Cos(a),wallHeight+r*Mathf.Sin(a));
                Vector3 ba=At(road,z,-r*Mathf.Cos(b),wallHeight+r*Mathf.Sin(b));
                Vector3 bb=At(road,other,-r*Mathf.Cos(b),wallHeight+r*Mathf.Sin(b));
                Quad(aa,ab,ba,bb);
            }
        }
        SetMesh(ribMesh);ribRenderer.sharedMaterial=portalStone;
    }
    void Portal(GTRoad road,double z,int facing){
        const int pieces=14;float r=innerRadius;
        for(int i=0;i<pieces;i++){
            float a=i/(float)pieces*Mathf.PI,b=(i+1f)/pieces*Mathf.PI;
            Vector3 innerA=At(road,z,-r*Mathf.Cos(a),wallHeight+r*Mathf.Sin(a));
            Vector3 innerB=At(road,z,-r*Mathf.Cos(b),wallHeight+r*Mathf.Sin(b));
            Vector3 outerA=At(road,z,-(r+1.25f)*Mathf.Cos(a),wallHeight+(r+1.25f)*Mathf.Sin(a));
            Vector3 outerB=At(road,z,-(r+1.25f)*Mathf.Cos(b),wallHeight+(r+1.25f)*Mathf.Sin(b));
            if(facing<0)Quad(innerA,innerB,outerA,outerB);else Quad(outerA,outerB,innerA,innerB);
        }
        for(int side=-1;side<=1;side+=2){
            float x=side*r,o=side*(r+1.25f);
            if(facing<0)Quad(At(road,z,x,0),At(road,z,o,0),At(road,z,x,wallHeight),At(road,z,o,wallHeight));
            else Quad(At(road,z,o,0),At(road,z,x,0),At(road,z,o,wallHeight),At(road,z,x,wallHeight));
        }
    }
    void BuildLampsAndMarkers(GTRoad road,GTPOISpan span,double start,double end){
        vertices.Clear();indices.Clear();uvs.Clear();
        int first=(int)Math.Ceiling((start-span.bodyStart)/lampSpacing);
        for(int i=first;;i++){
            double z=span.bodyStart+i*lampSpacing;if(z>=end-.01)break;
            // A bright narrow strip on each wall, with a dark gap between pairs.
            for(int side=-1;side<=1;side+=2){
                float x0=side*SideAtHeight(3.42f),x1=side*SideAtHeight(3.62f);
                Quad(At(road,z,x0,3.42f),At(road,z+1.7,x0,3.42f),At(road,z,x1,3.62f),At(road,z+1.7,x1,3.62f));
            }
        }
        SetMesh(lampMesh);lampRenderer.sharedMaterial=lampMaterial;
        vertices.Clear();indices.Clear();uvs.Clear();
        int markerStart=(int)Math.Ceiling((start-span.bodyStart)/100);
        for(int i=markerStart;;i++){
            double z=span.bodyStart+i*100;if(z>=end-.01)break;
            for(int side=-1;side<=1;side+=2){float x=side*(innerRadius-.08f);
                Quad(At(road,z,x,.68f),At(road,z+1.6,x,.68f),At(road,z,x,1.42f),At(road,z+1.6,x,1.42f));}
        }
        SetMesh(markerMesh);markerRenderer.sharedMaterial=markerMaterial;
        int lightCount=0;int firstLight=(int)Math.Ceiling((start-span.bodyStart)/realLightSpacing);
        for(int i=firstLight;;i++){
            double z=span.bodyStart+i*realLightSpacing;if(z>=end-.01)break;
            Light light=GetLight(lightCount++);light.transform.position=road.Lane(z,0)+Vector3.up*(wallHeight+innerRadius-.55f);
            light.transform.rotation=Quaternion.LookRotation(road.Tangent(z),Vector3.up);
            light.gameObject.SetActive(true);
        }
        for(int i=lightCount;i<lights.Count;i++)lights[i].gameObject.SetActive(false);
    }
    float SideAtHeight(float y){float rise=y-wallHeight;return Mathf.Sqrt(Mathf.Max(0,innerRadius*innerRadius-rise*rise))-.10f;}
    Light GetLight(int i){
        if(i<lights.Count)return lights[i];
        var go=new GameObject("Sparse tunnel bounce light");go.transform.SetParent(transform,false);
        var light=go.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.76f,.49f);
        light.range=15;light.intensity=lightLumens;light.shadows=LightShadows.None;
        go.AddComponent<HDAdditionalLightData>();lights.Add(light);return light;
    }
    void PlaceVolume(GTRoad road,double start,double end){
        if(!localVolume)return;
        var box=localVolume.GetComponent<BoxCollider>();if(!box)return;
        double from=Math.Abs(start-Span.bodyStart)<.01?Span.start:start;
        double to=Math.Abs(end-Span.bodyEnd)<.01?Span.end:end;
        double middle=(from+to)*.5;
        localVolume.transform.position=road.Sample(middle)+Vector3.up*3;
        localVolume.transform.rotation=Quaternion.LookRotation(road.Tangent(middle),Vector3.up);
        box.size=new Vector3(innerRadius*2+2,12,(float)(to-from)+24);
        localVolume.sharedProfile=Span.definition.environmentProfile;
        localVolume.blendDistance=20;localVolume.weight=0;
    }
    void HideLights(){foreach(var light in lights)if(light)light.gameObject.SetActive(false);}
    public override void Release(){base.Release();HideLights();}
    void OnDestroy(){foreach(var mesh in new[]{liningMesh,rockMesh,portalMesh,lampMesh,markerMesh,shoulderMesh,ribMesh})if(mesh)Destroy(mesh);}
}
}
