using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ArrowReplica {
 public sealed class HomeExposureService:MonoBehaviour {
  static HomeExposureService instance;
  HomeExposureRunner runner;
  UnityWebRequest request;
  bool verification,paused,focused=true;
  public static HomeExposureService Current=>instance;
  public bool Finished=>runner!=null&&runner.Finished;
  public int RequestCount=>runner==null?0:runner.RequestCount;
  public static void BeginForLaunch(bool isolatedVerification){
   if(!instance){var go=new GameObject("HomeExposureService");DontDestroyOnLoad(go);instance=go.AddComponent<HomeExposureService>();}
   instance.Begin(isolatedVerification);
  }
  public void Begin(bool isolatedVerification){
   if(runner!=null)return;instance=this;verification=isolatedVerification;
   runner=new HomeExposureRunner(new HomeExposureOptions{native=NativeAnalytics.Snapshot,country=()=>CountryService.Current.HasApiResult?CountryService.Current.CountryCode:NativeAnalytics.IsAndroid?"":CountryService.Current.CountryCode,language=()=>CountryService.ReportingLanguage,accountFallback=AccountId,readCode=()=>PlayerPrefs.GetString(WithdrawApi.KEY_USER_CODE,""),saveCode=WithdrawApi.CacheUserCode,foreground=()=>!paused&&focused,fetch=Fetch,attributionWaitSeconds=NativeAnalytics.IsAndroid?20:0});
   // Native startup registration is independent of payment entry and happens even for cached users.
   if(!verification&&NativeAnalytics.IsAndroid)StartCoroutine(Report());
  }
  IEnumerator Report(){yield return runner.Attempt();if(!string.IsNullOrEmpty(runner.LastError))Debug.LogWarning("[HomeExposure] "+runner.LastError);}
  public static IEnumerator EnsureUserCode(Action<string> done){
   string code=PlayerPrefs.GetString(WithdrawApi.KEY_USER_CODE,"");if(code!=""){done(code);yield break;}
   if(!instance||instance.runner==null||instance.verification){done("");yield break;}
   if(!instance.runner.Started)instance.StartCoroutine(instance.Report());
   while(instance&&!instance.runner.Finished)yield return null;
   done(PlayerPrefs.GetString(WithdrawApi.KEY_USER_CODE,""));
  }
  // GameScene exposure follows the launch registration even when an older userCode is cached.
  // This also gives non-Android UI previews one shared registration before their first UI event.
  public static IEnumerator EnsureLaunchUserCode(Action<string> done){
   if(!instance||instance.runner==null||instance.verification){done(PlayerPrefs.GetString(WithdrawApi.KEY_USER_CODE,""));yield break;}
   if(!instance.runner.Started)instance.StartCoroutine(instance.Report());
   while(instance&&!instance.runner.Finished)yield return null;
   done(PlayerPrefs.GetString(WithdrawApi.KEY_USER_CODE,""));
  }
  static string AccountId(){
   const string key="ArrowReplica.analyticsAccountId";string id=PlayerPrefs.GetString(key,"");
   if(id==""){id=Guid.NewGuid().ToString("N");PlayerPrefs.SetString(key,id);PlayerPrefs.Save();}return id;
  }
  IEnumerator Fetch(string body,Action<CountryHttpResult> done){
   string url=ApiEnvironment.Url("track/game-event");
   if(!ApiEnvironment.IsHttpUrl(url)){done(new CountryHttpResult{error="API base URL is not configured."});yield break;}
   using(request=new UnityWebRequest(url,"POST")){
    request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));request.downloadHandler=new DownloadHandlerBuffer();request.timeout=5;
    request.SetRequestHeader("Content-Type","application/json");ApiCredentials.Apply(request);request.SetRequestHeader("X-Session-Id",LaunchSession.Id);
    using(var httpLog=NetworkDebugLog.Begin(request)){
    var operation=httpLog.Send();float start=Time.realtimeSinceStartup;
    while(!operation.isDone&&Time.realtimeSinceStartup-start<5)yield return null;
    if(!operation.isDone)request.Abort();
    httpLog.Complete();
    done(new CountryHttpResult{status=request.responseCode,body=request.downloadHandler.text,error=request.result==UnityWebRequest.Result.Success?null:"Home exposure request failed."});
    }
   }
   request=null;
  }
  void OnApplicationPause(bool value){paused=value;}
  void OnApplicationFocus(bool value){focused=value;}
  void OnDestroy(){if(request!=null)request.Abort();if(instance==this)instance=null;}
 }
}
