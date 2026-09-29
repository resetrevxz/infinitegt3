using System;
using UnityEngine;

namespace InfiniteGT {
// Progress through a run, independent of global route coordinates and origin rebasing.
// 0.1 units per world metre makes 100 units roughly one kilometre of forward road.
[DefaultExecutionOrder(-70)]
public sealed class GTDriveMeter : MonoBehaviour {
    [Min(.0001f)] public float unitsPerWorldMeter=.1f;
    public GTRoad road;
    public GTSession session;
    public float Value { get; private set; }
    public double ForwardWorldMetres { get; private set; }
    public bool Running { get; private set; }
    double furthestRoute;

    public void BeginRun(){
        Value=0;ForwardWorldMetres=0;
        furthestRoute=road?road.RouteDistance:0;
        Running=true;
    }
    void Update(){
        if(!Running||!road||!session||session.menu||session.paused)return;
        double current=road.RouteDistance;
        double advance=Math.Max(0,current-furthestRoute);
        if(advance<=0)return;
        furthestRoute=current;
        ForwardWorldMetres+=advance;
        Value=(float)(ForwardWorldMetres*unitsPerWorldMeter);
    }
    // Debug override is intentionally non-persistent. Continued driving adds to this value.
    public void SetReviewValue(float units){
        Value=Mathf.Max(0,units);
        ForwardWorldMetres=Value/Mathf.Max(.0001f,unitsPerWorldMeter);
        furthestRoute=road?road.RouteDistance:0;
    }
}
}
