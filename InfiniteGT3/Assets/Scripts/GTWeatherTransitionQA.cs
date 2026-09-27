using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace InfiniteGT {
// Explicit opt-in stationary check. No normal-game startup or per-frame cost.
public sealed class GTWeatherTransitionQA : MonoBehaviour {
    public string runLabel="after";
    [Serializable] public sealed class Phase {
        public string name;
        public int frames, atmosphereCacheChanges;
        public float averageFPS, medianMs, p95Ms, worstMs;
    }
    [Serializable] public sealed class Report {
        public string scope="Stationary Editor weather comparison, accelerated 8-second cloud ramps; no screenshots during timing, no traffic. Not a hardware benchmark.";
        public string gpu, quality;
        public int width,height,errors,activeTraffic;
        public Phase[] phases;
        public bool completed;
    }
    public Report report=new Report();
    GTSession session;GTWeather weather;GTCar car;Func<int> atmosphereHash;
    void Log(string message,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error)report.errors++;}
    IEnumerator Start(){
        Application.logMessageReceived+=Log;
        yield return new WaitForSecondsRealtime(8);
        session=FindFirstObjectByType<GTSession>();weather=session.weather;car=session.car;
        session.Drive();car.externalInput=true;car.throttle=0;car.brake=1;car.steer=0;
        var sky=session.atmosphere.profile.components.Find(c=>c is PhysicallyBasedSky) as PhysicallyBasedSky;
        var method=typeof(PhysicallyBasedSky).GetMethod("GetPrecomputationHashCode",BindingFlags.Instance|BindingFlags.NonPublic,null,Type.EmptyTypes,null);
        atmosphereHash=(Func<int>)Delegate.CreateDelegate(typeof(Func<int>),sky,method);
        report.gpu=SystemInfo.graphicsDeviceName;report.quality=QualitySettings.names[QualitySettings.GetQualityLevel()];report.width=Screen.width;report.height=Screen.height;
        report.activeTraffic=FindObjectsByType<GTTraffic>(FindObjectsSortMode.None).Length;
        float transition=weather.transitionSeconds;
        weather.transitionSeconds=8;weather.SetReviewWeather(false);
        yield return new WaitForSeconds(1);
        var phases=new List<Phase>();
        yield return Measure("dry",4,phases);
        weather.BeginReviewTransition(true);yield return Measure("dry to rain",10,phases);
        weather.SetReviewWeather(true);yield return new WaitForSeconds(1);yield return Measure("rain",4,phases);
        weather.BeginReviewTransition(false);yield return Measure("rain to dry",10,phases);
        weather.transitionSeconds=transition;report.phases=phases.ToArray();report.completed=report.errors==0&&report.activeTraffic==0;
        Directory.CreateDirectory("../Review");File.WriteAllText("../Review/weather-transition-"+runLabel+".json",JsonUtility.ToJson(report,true));Debug.Log("GT_WEATHER_TRANSITION_QA_COMPLETE "+JsonUtility.ToJson(report));
        car.externalInput=false;session.Pause(true);Destroy(this);
    }
    IEnumerator Measure(string label,float seconds,List<Phase> result){
        var phase=new Phase{name=label};var samples=new List<float>(2048);int previous=atmosphereHash();float elapsed=0;
        while(elapsed<seconds){yield return null;float dt=Time.unscaledDeltaTime;elapsed+=dt;samples.Add(dt*1000);int current=atmosphereHash();if(current!=previous)phase.atmosphereCacheChanges++;previous=current;}
        samples.Sort();phase.frames=samples.Count;phase.averageFPS=phase.frames/elapsed;phase.medianMs=samples[samples.Count/2];phase.p95Ms=samples[Mathf.Min(samples.Count-1,Mathf.CeilToInt(samples.Count*.95f)-1)];phase.worstMs=samples[samples.Count-1];result.Add(phase);
    }
    void OnDestroy(){Application.logMessageReceived-=Log;if(car)car.externalInput=false;}
}
}
