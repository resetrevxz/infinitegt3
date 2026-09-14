#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using UnityEngine;
namespace InfiniteGT {
// Editor-only signal bench. It freezes the physical car and varies audio input state;
// this is not a vehicle handling or acceleration test.
public class GTAudioBench:MonoBehaviour {
 GTCar car;GTSession session;GTAudio sound;readonly List<float> data=new List<float>(48000*2*15);
 int frame,channels,rate;bool recording;float peak;double sum;int clipped;
 void Start(){car=FindFirstObjectByType<GTCar>();session=FindFirstObjectByType<GTSession>();sound=car.GetComponent<GTAudio>();session.Drive();car.enabled=false;car.body.isKinematic=true;rate=AudioSettings.outputSampleRate;channels=AudioSettings.speakerMode==AudioSpeakerMode.Mono?1:2;Time.captureFramerate=60;recording=AudioRenderer.Start();if(!recording)throw new Exception("Audio renderer did not start");}
 void Update(){float t=frame/60f;car.throttle=t<2?0:t<6?1:t<8?.35f:0;car.rpm=t<2?1000:t<6?Mathf.Lerp(1200,8800,(t-2)/4):t<8?7800:4400;car.speed=t<2?0:t<8?Mathf.Lerp(0,250,(t-2)/6):140;car.maxSlip=t>10&&t<12?.6f:0;car.gear=t<5?2:3;car.wet=t>12;}
 void LateUpdate(){if(!recording)return;int count=AudioRenderer.GetSampleCountForCaptureFrame()*channels;using(var buffer=new NativeArray<float>(count,Allocator.Temp)){if(!AudioRenderer.Render(buffer))throw new Exception("Audio capture failed");foreach(float sample in buffer){data.Add(sample);peak=Mathf.Max(peak,Mathf.Abs(sample));sum+=sample*sample;if(Mathf.Abs(sample)>=.999f)clipped++;}}
  frame++;if(frame<15*60)return;AudioRenderer.Stop();recording=false;Time.captureFramerate=0;
  Directory.CreateDirectory("../Review");WriteWav("../Review/audio-drive-bench.wav");
  string result="{\"scope\":\"Unity audio signal bench, not a driving or listening review\",\"sampleRate\":"+rate+",\"channels\":"+channels+",\"samples\":"+data.Count+",\"peak\":"+peak.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"rms\":"+Math.Sqrt(sum/Math.Max(1,data.Count)).ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"clippedSamples\":"+clipped+",\"shiftEvents\":"+sound.ShiftSounds+"}";
  File.WriteAllText("../Review/audio-bench.json",result);Debug.Log("GT_AUDIO_BENCH_COMPLETE "+result);enabled=false;
 }
 void WriteWav(string path){using(var writer=new BinaryWriter(File.Create(path))){int bytes=data.Count*2;writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+bytes);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)channels);writer.Write(rate);writer.Write(rate*channels*2);writer.Write((short)(channels*2));writer.Write((short)16);writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(bytes);foreach(float value in data)writer.Write((short)(Mathf.Clamp(value,-1,1)*32767));}}
 void OnDestroy(){if(recording)AudioRenderer.Stop();Time.captureFramerate=0;}
}
}

#endif
