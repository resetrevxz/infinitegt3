using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace InfiniteGT {
public static class GTPOIAuthoring {
    const string Data="Assets/GameData/POI/";
    [MenuItem("Infinite GT/Repair POI placeholder prefab")]
    public static void RepairPlaceholderPrefab(){
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode first.");
        var placeholder=PlaceholderPrefab();
        foreach(var guid in AssetDatabase.FindAssets("t:GTPOIDefinition",new[]{Data})){
            var path=AssetDatabase.GUIDToAssetPath(guid);
            var definition=AssetDatabase.LoadAssetAtPath<GTPOIDefinition>(path);
            if(!definition||definition.id=="mountain_tunnel")continue;
            definition.kitPrefab=placeholder;EditorUtility.SetDirty(definition);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("POI_PLACEHOLDER_PREFAB_REPAIRED");
    }
    [MenuItem("Infinite GT/Install POI director and mountain tunnel")]
    public static void Apply(){
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode before installing POIs.");
        var road=UnityEngine.Object.FindFirstObjectByType<GTRoad>();
        var session=UnityEngine.Object.FindFirstObjectByType<GTSession>();
        if(!road||!session||!road.car||!session.atmosphere)throw new InvalidOperationException("Load the existing Drive scene first.");
        Directory.CreateDirectory(Data);AssetDatabase.Refresh();
        var lining=Mat("Tunnel concrete lining",new Color(.13f,.15f,.16f),.27f,.08f);
        var rock=Mat("Tunnel mountain rock",new Color(.26f,.27f,.25f),.16f,0);
        var portal=Mat("Tunnel portal limestone",new Color(.38f,.37f,.33f),.19f,0);
        Surface(rock,"rock_face");Surface(portal,"rock_face");
        var lamp=Mat("Tunnel warm lamp",new Color(1,.67f,.31f),.55f,0);
        lamp.SetColor("_EmissiveColor",new Color(8.5f,4.8f,1.6f));lamp.EnableKeyword("_EMISSIVE_COLOR_MAP");EditorUtility.SetDirty(lamp);
        var marker=Mat("Tunnel reflective markers",new Color(.75f,.82f,.78f),.54f,.03f);
        var profile=TunnelProfile();
        var kit=TunnelPrefab(lining,rock,portal,lamp,marker,profile);
        var placeholder=PlaceholderPrefab();
        string[] ids={"mountain_tunnel","waterfall_tunnel","unfinished_road","lakeside_road","bridge","cave_tunnel","long_transit_tunnel"};
        string[] names={"Mountain tunnel","Waterfall tunnel","Unfinished road","Lakeside road","Bridge over water","Cave tunnel","Long transit tunnel"};
        float[] threshold={100,300,500,700,900,1100,1500};
        var definitions=new GTPOIDefinition[ids.Length];
        for(int i=0;i<ids.Length;i++){
            string path=Data+ids[i]+".asset";
            var def=AssetDatabase.LoadAssetAtPath<GTPOIDefinition>(path);
            if(!def){def=ScriptableObject.CreateInstance<GTPOIDefinition>();AssetDatabase.CreateAsset(def,path);}
            def.id=ids[i];def.displayName=names[i];def.unlockThreshold=threshold[i];def.weightRamp=i==0?140:220;
            def.baseWeight=1;def.bodyLengthRange=i==0?new Vector2(260,420):new Vector2(250,420);
            def.leadInMetres=110;def.leadOutMetres=110;def.cooldownWorldMetres=1900;
            def.kitPrefab=i==0?kit:placeholder;def.environmentProfile=i==0?profile:null;
            def.availableForSelection=i==0;def.biomeTags=Array.Empty<string>();
            def.nearSceneryClearance=i==0?9.5f:0;def.terrainCutHeight=-.3f;def.blocksRain=i==0;
            def.terrainBermHeight=i==0?12:0;def.terrainBermBand=new Vector3(8,20,80);
            if(i==6)def.bodyLengthRange=new Vector2(1700,2000);
            EditorUtility.SetDirty(def);definitions[i]=def;
        }
        var meter=session.GetComponent<GTDriveMeter>();if(!meter)meter=session.gameObject.AddComponent<GTDriveMeter>();
        meter.road=road;meter.session=session;meter.unitsPerWorldMeter=.1f;
        var director=session.GetComponent<GTPOIDirector>();if(!director)director=session.gameObject.AddComponent<GTPOIDirector>();
        director.road=road;director.meter=meter;director.session=session;director.definitions=definitions;
        director.normalStretchMetres=new Vector2(430,780);director.planAheadMetres=3000;
        var hud=session.GetComponent<GTPOIHUD>();if(!hud)hud=session.gameObject.AddComponent<GTPOIHUD>();
        hud.session=session;hud.meter=meter;hud.director=director;
        road.poiDirector=director;session.driveMeter=meter;session.poiDirector=director;
        EditorUtility.SetDirty(road);EditorUtility.SetDirty(session);EditorUtility.SetDirty(meter);EditorUtility.SetDirty(director);EditorUtility.SetDirty(hud);
        EditorSceneManager.MarkSceneDirty(road.gameObject.scene);
        EditorSceneManager.SaveScene(road.gameObject.scene);
        AssetDatabase.SaveAssets();Debug.Log("GT_POI_MOUNTAIN_TUNNEL_READY");
    }
    static Material Mat(string name,Color color,float smooth,float metal){
        string path=Data+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){mat=new Material(Shader.Find("HDRP/Lit"));AssetDatabase.CreateAsset(mat,path);}
        mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",smooth);mat.SetFloat("_Metallic",metal);
        mat.SetFloat("_DoubleSidedEnable",1);mat.SetFloat("_CullMode",0);mat.SetFloat("_CullModeForward",0);mat.EnableKeyword("_DOUBLESIDED_ON");
        mat.enableInstancing=true;EditorUtility.SetDirty(mat);return mat;
    }
    static void Surface(Material material,string source){
        var diffuse=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/"+source+"_diff.jpg");
        var normal=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/"+source+"_nor_gl.jpg");
        if(!diffuse||!normal)throw new FileNotFoundException("Missing tunnel source texture "+source);
        material.SetTexture("_BaseColorMap",diffuse);material.SetTexture("_NormalMap",normal);
        material.EnableKeyword("_NORMALMAP");material.EnableKeyword("_NORMALMAP_TANGENT_SPACE");
        EditorUtility.SetDirty(material);
    }
    static VolumeProfile TunnelProfile(){
        string path=Data+"Mountain tunnel atmosphere.asset";
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if(profile)return profile;
        profile=ScriptableObject.CreateInstance<VolumeProfile>();
        var exposure=profile.Add<Exposure>(true);exposure.mode.Override(ExposureMode.Fixed);exposure.fixedExposure.Override(10.7f);
        var fog=profile.Add<Fog>(true);fog.enabled.Override(true);fog.meanFreePath.Override(190);
        fog.albedo.Override(new Color(.38f,.42f,.46f));fog.baseHeight.Override(-10);fog.maximumHeight.Override(18);
        var bloom=profile.Add<Bloom>(true);bloom.intensity.Override(.23f);bloom.threshold.Override(1.4f);
        AssetDatabase.CreateAsset(profile,path);foreach(var component in profile.components)AssetDatabase.AddObjectToAsset(component,profile);
        return profile;
    }
    static GameObject TunnelPrefab(Material lining,Material rock,Material portal,Material lamp,Material marker,VolumeProfile profile){
        var root=new GameObject("Mountain tunnel kit");var kit=root.AddComponent<GTMountainTunnelKit>();
        kit.lining=lining;kit.outerRock=rock;kit.portalStone=portal;kit.lampMaterial=lamp;kit.markerMaterial=marker;
        var volumeGo=new GameObject("Spatial tunnel atmosphere");volumeGo.transform.SetParent(root.transform,false);
        var box=volumeGo.AddComponent<BoxCollider>();box.isTrigger=true;box.size=new Vector3(13,12,160);
        var volume=volumeGo.AddComponent<Volume>();volume.isGlobal=false;volume.priority=12;volume.blendDistance=20;volume.weight=0;
        volume.sharedProfile=profile;kit.localVolume=volume;
        var prefab=PrefabUtility.SaveAsPrefabAsset(root,Data+"Mountain tunnel kit.prefab");
        UnityEngine.Object.DestroyImmediate(root);return prefab;
    }
    static GameObject PlaceholderPrefab(){
        var root=new GameObject("POI placeholder kit");root.AddComponent<GTPOIPlaceholderKit>();
        var prefab=PrefabUtility.SaveAsPrefabAsset(root,Data+"POI placeholder kit.prefab");
        UnityEngine.Object.DestroyImmediate(root);return prefab;
    }
}
}
