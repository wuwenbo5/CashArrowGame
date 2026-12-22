using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ArrowReplica {
 public sealed class UiEventService:MonoBehaviour {
  static UiEventService instance;
  UiTrackDispatcher dispatcher;
  bool verification,paused,focused=true;
  UnityWebRequest activeRequest;
#if UNITY_EDITOR
  // Editor verification records events without loading native SDKs or making HTTP calls.
  public static Action<UiTrackEvent> VerificationObserver;
#endif
  public static void BeginForLaunch(bool isolatedVerification){
   if(instance)return;var go=new GameObject("UiEventService");DontDestroyOnLoad(go);instance=go.AddComponent<UiEventService>();instance.verification=isolatedVerification;
   instance.dispatcher=new UiTrackDispatcher(new UiTrackOptions{ensureUserCode=HomeExposureService.EnsureLaunchUserCode,native=NativeAnalytics.Snapshot,foreground=()=>!instance.paused&&instance.focused,fetch=instance.Fetch});
  }
  public static UiGameState Snapshot(GameApp app){
   // ArrowCash's board has no level timer. Payment's 15-minute timer is not a level timer.
   return app&&app.GameplayStarted&&app.Save!=null?new UiGameState{Level=app.Save.stage,Coin=app.Save.gold}:null;
  }
  public static void Page(GameApp app,string page,string from="",int? type=null){Submit(UiTrackingRules.Exposure(page,from,type,Snapshot(app),Now()));}
  public static UiTrackEvent CaptureClick(GameApp app,string page,string button){return UiTrackingRules.Button(page,button,Snapshot(app),Now());}
  public static void Click(GameApp app,string page,string button){Submit(CaptureClick(app,page,button));}
  public static void Submit(UiTrackEvent value){
   if(value==null)return;
#if UNITY_EDITOR
   if(VerificationObserver!=null){try{VerificationObserver(value);}catch(Exception){}return;}
#endif
   if(!instance||instance.verification||instance.dispatcher==null)return;
   if(instance.dispatcher.Enqueue(value)&&!instance.dispatcher.Busy)instance.StartCoroutine(instance.Flush());
  }
  static long Now()=>DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
  IEnumerator Flush(){var work=dispatcher.Flush();while(work.MoveNext())yield return work.Current;}
  IEnumerator Fetch(string endpoint,string body,Action<CountryHttpResult> done){
   if(endpoint!="button-click"&&endpoint!="page-exposure"){done(new CountryHttpResult{error="Unsupported UI tracking endpoint."});yield break;}
   string url=ApiEnvironment.Url("track/"+endpoint);
   if(!ApiEnvironment.IsHttpUrl(url)){done(new CountryHttpResult{error="UI tracking API is not configured."});yield break;}
   using(activeRequest=CreateRequest(url,body)){
    using(var httpLog=NetworkDebugLog.Begin(activeRequest)){
    var operation=httpLog.Send();float start=Time.realtimeSinceStartup;
    while(!operation.isDone&&Time.realtimeSinceStartup-start<5)yield return null;
    if(!operation.isDone)activeRequest.Abort();
    httpLog.Complete();
    done(new CountryHttpResult{status=activeRequest.responseCode,body=activeRequest.downloadHandler.text,error=activeRequest.result==UnityWebRequest.Result.Success?null:"UI tracking HTTP request failed."});
    }
   }activeRequest=null;
  }
  static UnityWebRequest CreateRequest(string url,string body){
   var request=new UnityWebRequest(url,"POST");request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));request.downloadHandler=new DownloadHandlerBuffer();request.timeout=5;
   request.SetRequestHeader("Content-Type","application/json");ApiCredentials.Apply(request);request.SetRequestHeader("X-Session-Id",LaunchSession.Id);return request;
  }
  void OnApplicationPause(bool value){paused=value;}
  void OnApplicationFocus(bool value){focused=value;}
  void OnDestroy(){if(activeRequest!=null)activeRequest.Abort();if(instance==this)instance=null;}
 }
}
