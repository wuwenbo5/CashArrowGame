using System.Collections.Generic;
using UnityEngine;
namespace ArrowReplica {
 // Each overlapping sound owns its pitch until playback completes.
 public class GameAudio:MonoBehaviour {
  readonly List<AudioSource> voices=new List<AudioSource>();
  readonly List<AudioSource> suspended=new List<AudioSource>();
  readonly List<KeyValuePair<string,AudioClip>> clips=new List<KeyValuePair<string,AudioClip>>();
  AudioSource piano;
  public int ActiveVoiceCount{get{int n=0;foreach(var v in voices)if(v.isPlaying)n++;return n;}}
  public void PlayPiano(string note){if(!piano){piano=gameObject.AddComponent<AudioSource>();piano.playOnAwake=false;piano.spatialBlend=0;voices.Add(piano);}piano.Stop();piano.clip=Clip(note);piano.pitch=1;piano.Play();LastVoice=piano;LastClip=note;RequestCount++;}
  public void StopPiano(){if(piano)piano.Stop();}
  public AudioSource LastVoice{get;private set;}
  public string LastClip{get;private set;}
  public int RequestCount{get;private set;}
  public AudioSource Play(string name,float pitch=1){
   var clip=Clip(name);
   AudioSource voice=null;foreach(var v in voices)if(!ReferenceEquals(v,piano)&&!v.isPlaying&&!suspended.Contains(v)){voice=v;break;}
   if(!voice){voice=gameObject.AddComponent<AudioSource>();voice.playOnAwake=false;voice.spatialBlend=0;voice.loop=false;voices.Add(voice);}
   voice.clip=clip;voice.pitch=pitch;voice.Play();LastVoice=voice;LastClip=name;RequestCount++;return voice;
  }
  AudioClip Clip(string name){foreach(var kv in clips)if(kv.Key==name)return kv.Value;var clip=Resources.Load<AudioClip>("Recovery/Audio/"+name);if(!clip)throw new System.InvalidOperationException("Missing sound "+name);clips.Add(new KeyValuePair<string,AudioClip>(name,clip));return clip;}
  public void StopAll(){foreach(var v in voices)v.Stop();suspended.Clear();}
  public void PauseAll(){foreach(var v in voices)if(v.isPlaying){v.Pause();suspended.Add(v);}}
  public void ResumeAll(){foreach(var v in suspended)if(v)v.UnPause();suspended.Clear();}
 }
}
