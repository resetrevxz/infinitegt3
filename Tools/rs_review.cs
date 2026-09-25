using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using InfiniteGT;
using System.IO;
public static class RSReview {
    public static string Capture() {
        var car=Object.FindFirstObjectByType<GTCar>();
        if(!Application.isPlaying) throw new System.InvalidOperationException("Capture in Play mode.");
        var obj=new GameObject("Temporary exterior review camera");
        var camera=obj.AddComponent<Camera>();camera.CopyFrom(car.driverCamera);camera.enabled=false;
        var hd=obj.AddComponent<HDAdditionalCameraData>();hd.antialiasing=HDAdditionalCameraData.AntialiasingMode.None;
        camera.fieldOfView=43;
        var target=new RenderTexture(1600,1000,24,RenderTextureFormat.ARGB32);target.Create();camera.targetTexture=target;
        var prior=RenderTexture.active;
        try {
            foreach(var view in new[]{("front",new Vector3(-4.6f,2.5f,5.7f)),("rear",new Vector3(4.7f,2.6f,-5.9f))}) {
                camera.transform.position=car.transform.TransformPoint(view.Item2);camera.transform.LookAt(car.transform.TransformPoint(new Vector3(0,.77f,0)));
                camera.Render();RenderTexture.active=target;
                var texture=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,target.width,target.height),0,0);texture.Apply();
                File.WriteAllBytes("../Review/gt3rs-game-"+view.Item1+".png",texture.EncodeToPNG());Object.DestroyImmediate(texture);
            }
        } finally {RenderTexture.active=prior;camera.targetTexture=null;target.Release();Object.DestroyImmediate(target);Object.DestroyImmediate(obj);}
        return "Captured front and rear; temporary camera removed.";
    }
}
