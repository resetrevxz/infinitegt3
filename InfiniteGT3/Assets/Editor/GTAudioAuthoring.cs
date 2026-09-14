using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace InfiniteGT {
public static class GTAudioAuthoring {
 [MenuItem("Infinite GT/Apply audio bank")]
 public static void Apply(){
  if(EditorApplication.isPlaying)throw new System.InvalidOperationException("Stop Play mode first.");
  AssetDatabase.Refresh();const string path="Assets/GameData/AudioBank.asset";
  var bank=AssetDatabase.LoadAssetAtPath<GTAudioBank>(path);
  if(!bank){bank=ScriptableObject.CreateInstance<GTAudioBank>();AssetDatabase.CreateAsset(bank,path);}
  bank.load=new AudioClip[bank.rpm.Length];bank.coast=new AudioClip[bank.rpm.Length];
  for(int i=0;i<bank.rpm.Length;i++){bank.load[i]=Clip("engine_load_"+(int)bank.rpm[i]);bank.coast[i]=Clip("engine_coast_"+(int)bank.rpm[i]);}
  bank.intake=Clip("intake");bank.wind=Clip("wind");bank.rolling=Clip("road_roll");bank.scrub=Clip("tire_scrub");bank.gravel=Clip("gravel");bank.rain=Clip("rain_cabin");bank.shift=Clip("shift");bank.suspension=Clip("suspension");bank.impact=Clip("impact");
  var audio=Object.FindFirstObjectByType<GTAudio>();audio.bank=bank;EditorUtility.SetDirty(bank);EditorUtility.SetDirty(audio);
  EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());AssetDatabase.SaveAssets();Debug.Log("GT_AUDIO_BANK_APPLIED");
 }
 static AudioClip Clip(string name){
  string path="Assets/Art/Audio/"+name+".wav";var importer=AssetImporter.GetAtPath(path) as AudioImporter;
  if(!importer)throw new System.IO.FileNotFoundException(path);
  var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;settings.sampleRateSetting=AudioSampleRateSetting.PreserveSampleRate;
  settings.preloadAudioData=true;importer.defaultSampleSettings=settings;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
 }
}
}
