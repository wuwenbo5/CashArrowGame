using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ArrowReplica {
 [Serializable] public class CountryEventBody {public string androidId,countryCode,appLanguage;public long deviceTime;}
 public sealed class CountryService:MonoBehaviour {
  public const int TimeoutSeconds=3;
  static CountryService instance;
  static readonly CountryProfile defaultProfile=CountryProfile.Fallback(new DeviceLocaleInfo{country="US",language="en"});
  readonly List<Action> callbacks=new List<Action>();
  CountryBootstrap bootstrap;
  UnityWebRequest activeRequest;
  bool destroying;
  bool preview,verification,retrying;
  string cacheKey;
  public event Action Changed;
  public static CountryProfile Current=>instance&&instance.bootstrap!=null?instance.bootstrap.Profile:defaultProfile;
  public static string ReportingLanguage=>!string.IsNullOrEmpty(Current.ApiAppLanguage)?Current.ApiAppLanguage:DeviceLocale.Read().language;
  public bool Ready=>bootstrap!=null&&bootstrap.Ready;
  public int RequestCount=>bootstrap==null?0:bootstrap.RequestCount;
  public string ApiCountryCode=>Current.HasApiResult?Current.CountryCode:preview?"US":"";
  public void Begin(bool verification,Action complete){
   if(Ready){complete?.Invoke();return;}if(complete!=null)callbacks.Add(complete);if(bootstrap!=null)return;
   instance=this;this.verification=verification;preview=verification||Application.platform==RuntimePlatform.WebGLPlayer;cacheKey="ArrowReplica.ip_city_cache.v1."+ApiEnvironment.BaseUrl;
   bootstrap=new CountryBootstrap(Options());
   StartCoroutine(Initialize());
  }
  CountryBootstrapOptions Options(){return new CountryBootstrapOptions{
    baseUrl=ApiEnvironment.BaseUrl,locale=verification?new DeviceLocaleInfo{country="US",language="en"}:DeviceLocale.Read(),
    preview=preview,
    readCache=()=>verification?"":PlayerPrefs.GetString(cacheKey,""),
    saveCache=value=>{if(!verification){PlayerPrefs.SetString(cacheKey,value);PlayerPrefs.Save();}},fetch=Fetch
   };}
  public IEnumerator EnsureApiResult(){
   while(!Ready)yield return null;if(ApiCountryCode!="")yield break;
   if(retrying){while(retrying)yield return null;yield break;}
   retrying=true;
   try{var retry=new CountryBootstrap(Options());yield return retry.Initialize();if(retry.Profile.HasApiResult){bootstrap=retry;if(Changed!=null)foreach(Action listener in Changed.GetInvocationList())try{listener();}catch(Exception){ }}}
   finally{retrying=false;}
  }
  IEnumerator Initialize(){
   try{yield return bootstrap.Initialize();}
   finally{
    if(!string.IsNullOrEmpty(bootstrap.LastError))Debug.LogWarning("[CountryService] "+bootstrap.LastError);
    var pending=callbacks.ToArray();callbacks.Clear();if(!destroying)foreach(var callback in pending)callback();
   }
  }
  IEnumerator Fetch(string url,Action<CountryHttpResult> complete){
   using(var request=UnityWebRequest.Get(url)){
    activeRequest=request;request.SetRequestHeader("Content-Type","application/json");ApiCredentials.Apply(request);request.timeout=TimeoutSeconds;
    using(var httpLog=NetworkDebugLog.Begin(request)){
    var operation=httpLog.Send();float started=Time.realtimeSinceStartup;bool timedOut=false;
    while(!operation.isDone){if(Time.realtimeSinceStartup-started>=TimeoutSeconds){timedOut=true;request.Abort();break;}yield return null;}
    httpLog.Complete();
    complete(new CountryHttpResult{status=request.responseCode,body=request.downloadHandler.text,error=timedOut?"Country API timed out.":request.result==UnityWebRequest.Result.Success?null:request.error});activeRequest=null;
    }
   }
  }
  public static string EventBody(string deviceId,long deviceTime){return JsonUtility.ToJson(new CountryEventBody{androidId=deviceId,deviceTime=deviceTime,countryCode=Current.CountryCode,appLanguage=ReportingLanguage});}
  void OnDestroy(){destroying=true;if(activeRequest!=null)activeRequest.Abort();if(instance==this)instance=null;}
 }
}
