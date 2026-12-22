using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ArrowReplica {
 public static class AppRuntimeInfo {
  public static string Version(){
#if UNITY_ANDROID && !UNITY_EDITOR
   try{using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))using(var manager=activity.Call<AndroidJavaObject>("getPackageManager"))using(var info=manager.Call<AndroidJavaObject>("getPackageInfo",activity.Call<string>("getPackageName"),0)){string version=info.Get<string>("versionName");if(!string.IsNullOrWhiteSpace(version))return version.Trim();}}
   catch(AndroidJavaException){ }
#endif
   return (Application.version??"").Trim();
  }
 }
 public sealed class UserConfigService:MonoBehaviour {
  public const int TimeoutSeconds=5;
  UserConfigRunner runner;
  UnityWebRequest activeRequest;
  string sessionId;
  bool paused,focused=true,destroying;
  UserConfigData isolatedConfig;
  public event Action Changed;
  public Func<string,bool> InitializeAdjust;
  public UserConfigData Data=>isolatedConfig??runner?.Data??UserConfigData.Defaults(Application.version);
  public bool WithdrawalEnabled=>Data.ShowBtnFlag;
  public bool RetentionEnabled=>Data.WhetherRetain;
  public int RequestCount=>runner==null?0:runner.RequestCount;
  public bool Received=>runner!=null&&runner.Received;
  public void Begin(CountryService country,bool verification){
   if(runner!=null||isolatedConfig!=null)return;
   if(verification){isolatedConfig=UserConfigData.Defaults(Application.version);isolatedConfig.ShowBtnFlag=true;return;}
   sessionId=LaunchSession.Id;
   bool android=false;
#if UNITY_ANDROID && !UNITY_EDITOR
   android=true;
#endif
   runner=new UserConfigRunner(new UserConfigOptions{localVersion=AppRuntimeInfo.Version(),requireAdjustToken=android,apiCountryCode=()=>country?country.ApiCountryCode:"",deviceLanguage=()=>DeviceLocale.Read().language,refreshCountry=()=>country.EnsureApiResult(),fetch=Fetch,initializeAdjust=InitializeAdjust});
   runner.SetBackground(paused||!focused);runner.Changed+=()=>Changed?.Invoke();StartCoroutine(Attempt());
  }
  IEnumerator Attempt(){var work=runner.Attempt();while(work.MoveNext())yield return work.Current;if(!destroying&&!string.IsNullOrEmpty(runner.LastError))Debug.LogWarning("[UserConfig] "+runner.LastError);}
  void Update(){if(runner!=null&&runner.RetryDue)StartCoroutine(Attempt());}
  void OnApplicationPause(bool value){paused=value;SetBackground();}
  void OnApplicationFocus(bool value){focused=value;SetBackground();}
  void SetBackground(){runner?.SetBackground(paused||!focused);}
  // This factory starts HTTP synchronously when getCity's completion callback invokes Begin.
  IEnumerator Fetch(string body,Action<CountryHttpResult> complete){
   string url=ApiEnvironment.Url("user/config/get");
   if(!ApiEnvironment.IsHttpUrl(url)){complete(new CountryHttpResult{error="User config API URL is unavailable."});return Empty();}
   try{
    activeRequest=CreateRequest(url,body,sessionId);
    var request=activeRequest;var httpLog=NetworkDebugLog.Begin(request);UnityWebRequestAsyncOperation operation;try{operation=httpLog.Send();}catch{httpLog.Dispose();throw;}return Await(request,operation,httpLog,complete);
   }catch(Exception){activeRequest?.Dispose();activeRequest=null;complete(new CountryHttpResult{error="User config request could not be started."});return Empty();}
  }
  static UnityWebRequest CreateRequest(string url,string body,string session){
   var request=new UnityWebRequest(url,"POST");request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));request.downloadHandler=new DownloadHandlerBuffer();
   request.SetRequestHeader("Content-Type","application/json");ApiCredentials.Apply(request);request.SetRequestHeader("X-Session-Id",session);
   request.SetRequestHeader("Cache-Control","no-cache, no-store, max-age=0");request.SetRequestHeader("Pragma","no-cache");request.timeout=TimeoutSeconds;return request;
  }
  static IEnumerator Empty(){yield break;}
  IEnumerator Await(UnityWebRequest request,UnityWebRequestAsyncOperation operation,NetworkDebugLog.Exchange httpLog,Action<CountryHttpResult> complete){
   using(request)using(httpLog){float started=Time.realtimeSinceStartup;bool timedOut=false;
    while(!operation.isDone){if(Time.realtimeSinceStartup-started>=TimeoutSeconds){timedOut=true;request.Abort();break;}yield return null;}
    httpLog.Complete();
    complete(new CountryHttpResult{status=request.responseCode,body=request.downloadHandler.text,error=timedOut?"User config request timed out.":request.result==UnityWebRequest.Result.Success?null:request.error});if(activeRequest==request)activeRequest=null;
   }
  }
  void OnDestroy(){destroying=true;if(activeRequest!=null)activeRequest.Abort();}
 }
}
