using System;
using System.Collections.Generic;
using UnityEngine;

namespace InfiniteGT {
public enum GTPOIPhase { Normal, LeadIn, Body, LeadOut }

// Distances stay in the road's global double coordinate system across rebases.
public sealed class GTPOISpan {
    public GTPOIDefinition definition;
    public double start,bodyStart,bodyEnd,end;
    public int ordinal;
    public GTPOIPhase PhaseAt(double z){
        if(z<start||z>=end)return GTPOIPhase.Normal;
        if(z<bodyStart)return GTPOIPhase.LeadIn;
        return z<bodyEnd?GTPOIPhase.Body:GTPOIPhase.LeadOut;
    }
    public float WeightAt(double z){
        var phase=PhaseAt(z);
        if(phase==GTPOIPhase.Body)return 1;
        if(phase==GTPOIPhase.LeadIn)return Ease((float)((z-start)/(bodyStart-start)));
        if(phase==GTPOIPhase.LeadOut)return 1-Ease((float)((z-bodyEnd)/(end-bodyEnd)));
        return 0;
    }
    static float Ease(float t){t=Mathf.Clamp01(t);return t*t*(3-2*t);}
}

// A seeded route plan that sits on top of GTRoad's unchanged analytic centreline.
[DefaultExecutionOrder(-60)]
public sealed class GTPOIDirector : MonoBehaviour {
    public GTRoad road;
    public GTDriveMeter meter;
    public GTSession session;
    public GTPOIDefinition[] definitions;
    public int seed=9922022;
    [Tooltip("World metres of calm road between any two POIs.")]
    public Vector2 normalStretchMetres=new Vector2(430,780);
    [Min(1600)] public float planAheadMetres=3000;
    public bool unlockAllForReview;
    public GTPOIDefinition CurrentDefinition { get; private set; }
    public GTPOIPhase CurrentPhase { get; private set; }
    public float CurrentWeight { get; private set; }
    public IReadOnlyList<GTPOISpan> Spans=>spans;
    public int ActiveChunkCount=>active.Count;

    readonly List<GTPOISpan> spans=new List<GTPOISpan>();
    readonly Dictionary<string,double> lastEnd=new Dictionary<string,double>();
    readonly Dictionary<int,List<GTPOIKit>> active=new Dictionary<int,List<GTPOIKit>>();
    readonly Dictionary<GameObject,Stack<GTPOIKit>> pool=new Dictionary<GameObject,Stack<GTPOIKit>>();
    System.Random random;
    Transform poolRoot;
    double cursor;
    int ordinal;
    string previousId;
    GTPOIDefinition previousDefinition;
    bool initialized;

    void EnsureInitialized(){
        if(initialized)return;
        initialized=true;random=new System.Random(seed);
        cursor=road?road.RouteDistance:0;
        var go=new GameObject("Pooled POI modules");go.transform.SetParent(transform,false);poolRoot=go.transform;
    }
    public void BeginRun(){
        EnsureInitialized();
        var oldChunks=new List<int>(active.Keys);
        foreach(int index in oldChunks)ReleaseChunk(index);
        spans.Clear();lastEnd.Clear();previousId=null;previousDefinition=null;ordinal=0;
        random=new System.Random(seed);cursor=road?road.RouteDistance:0;
        CurrentDefinition=null;CurrentPhase=GTPOIPhase.Normal;CurrentWeight=0;
        if(road){foreach(int index in oldChunks)road.RebuildPOIChunks((double)index*GTRoad.ChunkLength,((double)index+1)*GTRoad.ChunkLength-.01);road.RefreshPOI();}
    }
    void Update(){
        if(!road||!meter)return;
        EnsurePlannedThrough(road.RouteDistance+planAheadMetres);
        if(session&&(session.menu||session.paused))return;
        Sample(road.RouteDistance,out var current,out var phase,out var weight);
        CurrentDefinition=current?.definition;CurrentPhase=phase;CurrentWeight=weight;
        foreach(var pair in active)foreach(var kit in pair.Value)
            kit.SetBlend(current!=null&&kit.Span==current?weight:0);
        while(spans.Count>0&&spans[0].end<road.RouteDistance-900)spans.RemoveAt(0);
    }
    public void EnsurePlannedThrough(double until){
        EnsureInitialized();
        int guard=0;
        while(cursor<until&&guard++<128){
            double next=cursor+Range(normalStretchMetres.x,normalStretchMetres.y);
            float predictedUnits=meter?meter.Value+(float)Math.Max(0,next-road.RouteDistance)*meter.unitsPerWorldMeter:0;
            var selected=Select(next,predictedUnits);
            if(!selected){cursor=next;continue;}
            AddSpan(selected,next);
        }
    }
    GTPOIDefinition Select(double next,float units){
        if(definitions==null)return null;
        float total=0;
        foreach(var definition in definitions)total+=EligibleWeight(definition,next,units);
        if(total<=0)return null;
        float roll=(float)random.NextDouble()*total;
        foreach(var definition in definitions){roll-=EligibleWeight(definition,next,units);if(roll<=0&&EligibleWeight(definition,next,units)>0)return definition;}
        return null;
    }
    float EligibleWeight(GTPOIDefinition definition,double next,float units){
        if(!definition||!definition.kitPrefab)return 0;
        // With only one reviewed kit installed, a repeat is allowed after its
        // cooldown and a normal stretch; otherwise prefer a different POI.
        if(string.Equals(previousId,definition.id,StringComparison.Ordinal)&&CountAvailable(units)>1)return 0;
        if(!definition.AllowsPrevious(previousId)||(previousDefinition&&!previousDefinition.AllowsNext(definition.id)))return 0;
        if(lastEnd.TryGetValue(definition.id,out var prior)&&next-prior<definition.cooldownWorldMetres)return 0;
        if(unlockAllForReview)return definition.availableForSelection?definition.baseWeight:0;
        return definition.SelectionWeight(units);
    }
    int CountAvailable(float units){
        int count=0;if(definitions==null)return count;
        foreach(var d in definitions)if(d&&d.kitPrefab&&(unlockAllForReview?d.availableForSelection:d.SelectionWeight(units)>0))count++;
        return count;
    }
    GTPOISpan AddSpan(GTPOIDefinition definition,double start){
        double body=Math.Max(40,Range(definition.bodyLengthRange.x,definition.bodyLengthRange.y));
        var span=new GTPOISpan{definition=definition,start=start,bodyStart=start+definition.leadInMetres,
            bodyEnd=start+definition.leadInMetres+body,end=start+definition.leadInMetres+body+definition.leadOutMetres,ordinal=ordinal++};
        spans.Add(span);lastEnd[definition.id]=span.end;previousId=definition.id;previousDefinition=definition;cursor=span.end;
        return span;
    }
    float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
    public void Sample(double z,out GTPOISpan span,out GTPOIPhase phase,out float weight){
        span=null;phase=GTPOIPhase.Normal;weight=0;
        for(int i=0;i<spans.Count;i++){
            var candidate=spans[i];if(z<candidate.start)break;
            if(z<candidate.end){span=candidate;phase=candidate.PhaseAt(z);weight=candidate.WeightAt(z);return;}
        }
    }
    public float SceneryClearance(double z,float x){
        Sample(z,out var span,out _,out _);
        return SceneryClearance(span,z,x);
    }
    float SceneryClearance(GTPOISpan span,double z,float x){
        if(span==null||span.definition.nearSceneryClearance<=0||z<span.bodyStart-35||z>span.bodyEnd+35)return 0;
        float approach=Mathf.SmoothStep(0,1,Mathf.Clamp01((float)(z-span.bodyStart+35)/30));
        float departure=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((float)(z-span.bodyEnd-5)/30));
        float along=approach*departure;
        float across=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(span.definition.nearSceneryClearance-3,span.definition.nearSceneryClearance,Mathf.Abs(x)));
        return along*across;
    }
    public float TerrainHeight(double z,float x,float original){
        Sample(z,out var span,out _,out _);
        if(span==null)return original;
        float clear=SceneryClearance(span,z,x);
        float result=Mathf.Lerp(original,Mathf.Min(original,span.definition.terrainCutHeight),clear);
        var definition=span.definition;
        if(definition.terrainBermHeight<=0)return result;
        float a=Mathf.Abs(x);var band=definition.terrainBermBand;
        if(a<band.x||a>band.z)return result;
        float rise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(band.x,band.y,a));
        float fall=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(band.y,band.z,a));
        float approach=Mathf.SmoothStep(0,1,Mathf.Clamp01((float)(z-span.bodyStart+55)/45));
        float departure=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((float)(z-span.bodyEnd-10)/45));
        float noise=Mathf.PerlinNoise((float)(z%100000)*.043f+77,a*.055f+31);
        return Mathf.Max(result,definition.terrainBermHeight*rise*fall*approach*departure*(.85f+noise*.3f));
    }
    public void DecorateChunk(Transform chunk,int index){
        if(!chunk)return;
        EnsurePlannedThrough((index+1d)*GTRoad.ChunkLength);
        ReleaseChunk(index);
        double from=(double)index*GTRoad.ChunkLength,to=from+GTRoad.ChunkLength;
        foreach(var span in spans){
            if(span.start>=to)break;if(span.end<=from||!span.definition.kitPrefab)continue;
            var kit=Rent(span.definition.kitPrefab);
            kit.transform.SetParent(chunk,false);kit.transform.localPosition=Vector3.zero;kit.transform.localRotation=Quaternion.identity;kit.transform.localScale=Vector3.one;kit.Place(road,span,index);
            if(!active.TryGetValue(index,out var list)){list=new List<GTPOIKit>(1);active.Add(index,list);}list.Add(kit);
        }
    }
    GTPOIKit Rent(GameObject prefab){
        if(pool.TryGetValue(prefab,out var stack)&&stack.Count>0)return stack.Pop();
        var instance=Instantiate(prefab,poolRoot);
        var kit=instance.GetComponent<GTPOIKit>();
        if(!kit)throw new InvalidOperationException("POI prefab requires a GTPOIKit: "+prefab.name);
        kit.prefabKey=prefab;return kit;
    }
    public void ReleaseChunk(int index){
        if(!active.TryGetValue(index,out var list))return;
        foreach(var kit in list){
            if(!kit)continue;kit.Release();kit.transform.SetParent(poolRoot,false);
            if(!pool.TryGetValue(kit.prefabKey,out var stack)){stack=new Stack<GTPOIKit>();pool.Add(kit.prefabKey,stack);}stack.Push(kit);
        }
        active.Remove(index);
    }
    public void ForceSpawn(string id){
        if(definitions==null)return;
        GTPOIDefinition chosen=null;foreach(var d in definitions)if(d&&d.id==id){chosen=d;break;}
        if(!chosen||!chosen.kitPrefab)return;
        EnsureInitialized();double here=road.RouteDistance;
        for(int i=spans.Count-1;i>=0;i--)if(spans[i].end>here)spans.RemoveAt(i);
        lastEnd.Clear();previousId=null;previousDefinition=null;
        cursor=here+95;AddSpan(chosen,cursor);
        road.RebuildPOIChunks(here,spans[spans.Count-1].end);
    }
    public void SetUnlockAllForReview(bool value){
        if(unlockAllForReview==value)return;
        unlockAllForReview=value;
        if(!road)return;
        double here=road.RouteDistance;
        for(int i=spans.Count-1;i>=0;i--)if(spans[i].start>here)spans.RemoveAt(i);
        lastEnd.Clear();previousId=null;previousDefinition=null;
        if(spans.Count>0){var tail=spans[spans.Count-1];cursor=tail.end;lastEnd[tail.definition.id]=tail.end;previousId=tail.definition.id;previousDefinition=tail.definition;}
        else cursor=here;
        EnsurePlannedThrough(here+planAheadMetres);
        foreach(var span in spans)if(span.start>here&&span.start<here+11*GTRoad.ChunkLength)
            road.RebuildPOIChunks(span.start,span.end);
        road.RefreshPOI();
    }
}
}
