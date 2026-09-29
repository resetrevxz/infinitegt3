using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace InfiniteGT {
[CreateAssetMenu(menuName="Infinite GT/Point of interest")]
public sealed class GTPOIDefinition : ScriptableObject {
    public string id;
    public string displayName;
    [Tooltip("The POI becomes eligible above this drive-meter value.")]
    [Min(0)] public float unlockThreshold=100;
    [Tooltip("Drive-meter units over which selection weight eases from zero to full.")]
    [Min(.01f)] public float weightRamp=120;
    [Min(0)] public float baseWeight=1;
    [Tooltip("Body length in world metres, excluding approach and departure.")]
    public Vector2 bodyLengthRange=new Vector2(240,360);
    [Min(25)] public float leadInMetres=90;
    [Min(25)] public float leadOutMetres=100;
    [Min(0)] public float cooldownWorldMetres=1800;
    [Tooltip("Empty allows any previous POI. IDs are case-sensitive.")]
    public string[] allowedPredecessors=Array.Empty<string>();
    [Tooltip("Empty allows any next POI. IDs are case-sensitive.")]
    public string[] allowedSuccessors=Array.Empty<string>();
    public VolumeProfile environmentProfile;
    public GameObject kitPrefab;
    public AudioClip ambientAudio;
    public string[] biomeTags=Array.Empty<string>();
    [Min(0)] public float nearSceneryClearance;
    public float terrainCutHeight=-.4f;
    [Tooltip("Extra earth around a tunnel shell, in world metres. Zero leaves the original terrain.")]
    [Min(0)] public float terrainBermHeight;
    public Vector3 terrainBermBand=new Vector3(8,20,80);
    public bool blocksRain;
    [Tooltip("Keep false until this POI has a built and inspected kit.")]
    public bool availableForSelection;

    public float SelectionWeight(float driveUnits){
        if(!availableForSelection||!kitPrefab||driveUnits<=unlockThreshold)return 0;
        float t=Mathf.Clamp01((driveUnits-unlockThreshold)/Mathf.Max(.01f,weightRamp));
        return baseWeight*t*t*(3-2*t);
    }
    public bool AllowsPrevious(string id)=>Allows(allowedPredecessors,id);
    public bool AllowsNext(string id)=>Allows(allowedSuccessors,id);
    static bool Allows(string[] list,string id){
        if(list==null||list.Length==0)return true;
        foreach(var candidate in list)if(string.Equals(candidate,id,StringComparison.Ordinal))return true;
        return false;
    }
    void OnValidate(){
        bodyLengthRange.x=Mathf.Max(40,bodyLengthRange.x);
        bodyLengthRange.y=Mathf.Max(bodyLengthRange.x,bodyLengthRange.y);
    }
}
}
