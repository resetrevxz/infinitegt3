using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InfiniteGT {
/// <summary>Opt-in geometry parity and bounded surface-query timing checks.</summary>
public static class GTMeshGenerationChecks {
    [Serializable] public sealed class Report {
        public string scope="Editor geometry parity and surface-query microbenchmark; not an FPS benchmark.";
        public int vertexChecks, placementChecks, topologyChecks, seamChecks, benchmarkQueries;
        public float maxPositionError, maxRebasedError;
        public double uncachedMilliseconds, cachedMilliseconds;
        public long uncachedQueryAllocations, cachedQueryAllocations;
        public bool passed;
    }
    static void Require(bool valid,string message) { if (!valid) throw new Exception(message); }

    [MenuItem("Infinite GT/Check mesh generation")]
    public static string Run() {
        var report=new Report();
        var root=new GameObject("Temporary mesh checks") {hideFlags=HideFlags.HideAndDontSave};
        var road=root.AddComponent<GTRoad>();road.enabled=false;
        try {
            var rng=new System.Random(319);
            foreach(bool calibration in new[]{false,true}) foreach(int index in new[]{-3,0,9,25}) {
                road.calibration=calibration;road.origin=index==25?3000:0;
                double start=(double)index*GTRoad.ChunkLength;
                var cache=new GTChunkSurface(road,index,(z,x)=>new Color((float)(z%17)/17,Mathf.Abs(x)/1400,0,1));
                for(int row=0;row<GTChunkSurface.Rows;row++) for(int side=-1;side<=1;side+=2) for(int col=0;col<GTChunkSurface.Columns;col++) {
                    double z=start+row*4;float x=side*GTChunkSurface.Lateral(col);
                    Require(Vector3.Distance(cache.Point(row,side,col),road.TerrainPoint(z,x))<.00001f,"Terrain vertex changed");
                    float height=road.TerrainHeight(z,x);var uv=new Vector2((x+Mathf.Sign(x)*height*.7f)/4,(float)(z%18000)/4);
                    Require(cache.UV(row,side,col)==uv,"Terrain UV changed");
                    Require(cache.Blend(row,side,col)==new Color((float)(z%17)/17,Mathf.Abs(x)/1400,0,1),"Appearance callback lost");
                    report.vertexChecks++;
                }
                for(int sample=0;sample<1500;sample++) {
                    double z=start+rng.NextDouble()*GTRoad.ChunkLength;float x=(sample%2==0?-1:1)*(3.7f+(float)rng.NextDouble()*1396.3f);
                    float error=Vector3.Distance(cache.SurfacePoint(z,x,road.origin),road.SurfacePointUncached(z,x));
                    report.maxPositionError=Mathf.Max(report.maxPositionError,error);Require(error<.00001f,"Scenery placement changed");report.placementChecks++;
                }
                var next=new GTChunkSurface(road,index+1);
                for(int side=-1;side<=1;side+=2)for(int col=0;col<GTChunkSurface.Columns;col++) {
                    Require(cache.Point(40,side,col)==next.Point(0,side,col),"Chunk seam opened");report.seamChecks++;
                }
                // Queries must follow the existing chunk transform across a rebase.
                double before=road.origin;road.origin+=3000;
                for(int sample=0;sample<250;sample++) {
                    double z=start+rng.NextDouble()*160;float x=(sample%2==0?-1:1)*(3.7f+(float)rng.NextDouble()*90);
                    var expected=cache.SurfacePoint(z,x,before)-Vector3.forward*3000;
                    var actual=cache.SurfacePoint(z,x,road.origin);
                    Require(actual==expected,"Cached samples did not follow origin shift");
                    float error=Vector3.Distance(actual,road.SurfacePointUncached(z,x));
                    report.maxRebasedError=Mathf.Max(report.maxRebasedError,error);Require(error<.001f,"Rebase diverged from analytic surface");report.placementChecks++;
                }
            }
            // Compare index order to the original loops, including opposite bank winding.
            foreach(int columns in new[]{1,3,5,9})foreach(bool reverse in new[]{false,true}) {
                var actual=new List<int>();GTMeshTopology.AddGrid(actual,columns,40,reverse);int at=0;
                for(int row=0;row<40;row++)for(int col=0;col<columns;col++) {
                    int a=row*(columns+1)+col,n=a+columns+1;
                    int[] expected=reverse?new[]{a,a+1,n,a+1,n+1,n}:new[]{a,n,a+1,a+1,n,n+1};
                    foreach(int index in expected){Require(actual[at++]==index,"Grid topology changed");report.topologyChecks++;}
                }
            }
            road.calibration=false;road.origin=0;
            var benchmarkCache=new GTChunkSurface(road,9);const int samples=20000;
            var zValues=new double[samples];var xValues=new float[samples];
            for(int i=0;i<samples;i++){zValues[i]=1440+rng.NextDouble()*160;xValues[i]=(i%2==0?-1:1)*(3.7f+(float)rng.NextDouble()*120);}
            Vector3 consume=Vector3.zero;
            for(int i=0;i<200;i++){consume+=road.SurfacePointUncached(zValues[i],xValues[i]);consume+=benchmarkCache.SurfacePoint(zValues[i],xValues[i],0);}
            var watch=new Stopwatch();long allocations=GC.GetAllocatedBytesForCurrentThread();watch.Start();
            for(int i=0;i<samples;i++)consume+=road.SurfacePointUncached(zValues[i],xValues[i]);
            watch.Stop();report.uncachedMilliseconds=watch.Elapsed.TotalMilliseconds;report.uncachedQueryAllocations=GC.GetAllocatedBytesForCurrentThread()-allocations;
            watch.Reset();allocations=GC.GetAllocatedBytesForCurrentThread();watch.Start();
            for(int i=0;i<samples;i++)consume+=benchmarkCache.SurfacePoint(zValues[i],xValues[i],0);
            watch.Stop();report.cachedMilliseconds=watch.Elapsed.TotalMilliseconds;report.cachedQueryAllocations=GC.GetAllocatedBytesForCurrentThread()-allocations;report.benchmarkQueries=samples;
            Require(!float.IsNaN(consume.y),"Invalid surface data");report.passed=true;
            string json=JsonUtility.ToJson(report,true);Directory.CreateDirectory("../Review");File.WriteAllText("../Review/mesh-generation-checks.json",json);UnityEngine.Debug.Log("GT_MESH_GENERATION_CHECKS_PASSED "+json);return json;
        }finally{Object.DestroyImmediate(root);}
    }
}
}
