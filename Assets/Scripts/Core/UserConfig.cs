using System;
using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ArrowReplica {
 public enum StartupUpdateMode {None,Optional,Force}
 public sealed class UserConfigData {
  public string CurrentVersion{get;internal set;}
  public bool VersionMatch{get;internal set;}=true;
  public bool ForceUpdate{get;internal set;}
  public bool WhetherRetain{get;internal set;}=true;
  public bool ShowBtnFlag{get;set;}
  public string AdjustToken{get;internal set;}="";
  public bool HasAdjustToken=>Regex.IsMatch(AdjustToken??"","^[A-Za-z0-9]{12}$");
  public StartupUpdateMode UpdateMode=>ForceUpdate?StartupUpdateMode.Force:!VersionMatch?StartupUpdateMode.Optional:StartupUpdateMode.None;
  public static UserConfigData Defaults(string localVersion){return new UserConfigData{CurrentVersion=(localVersion??"").Trim()};}
  public bool SameAs(UserConfigData value){return value!=null&&CurrentVersion==value.CurrentVersion&&VersionMatch==value.VersionMatch&&ForceUpdate==value.ForceUpdate&&WhetherRetain==value.WhetherRetain&&ShowBtnFlag==value.ShowBtnFlag&&AdjustToken==value.AdjustToken;}
 }
 [Serializable] public sealed class UserConfigBody {public string appVersion,countryCode,appLanguage;}
 public static class UserConfigRules {
  public static string RequestBody(string version,string apiCountryCode,string deviceLanguage){
   string code=CountryRules.CountryCode(apiCountryCode);if(code=="")return "";
   return JsonUtility.ToJson(new UserConfigBody{appVersion=(version??"").Trim(),countryCode=code,appLanguage=(deviceLanguage??"").Trim().ToLowerInvariant()});
  }
  public static bool TryResponse(CountryHttpResult response,string localVersion,out UserConfigData config){
   config=null;if(response==null||response.status!=200||!string.IsNullOrEmpty(response.error)||string.IsNullOrWhiteSpace(response.body)||response.body.Length>1024*1024)return false;
   try{
    var root=JObject.Parse(response.body);double code;if(!double.TryParse(root["code"]?.ToString(),NumberStyles.Float,CultureInfo.InvariantCulture,out code)||code!=200)return false;
    var data=root["data"] as JObject;if(data==null)return false;config=UserConfigData.Defaults(localVersion);
    if(data["currentVersion"]?.Type==JTokenType.String&&!string.IsNullOrWhiteSpace(data["currentVersion"].Value<string>()))config.CurrentVersion=data["currentVersion"].Value<string>().Trim();
    if(data["versionMatch"]?.Type==JTokenType.Boolean)config.VersionMatch=data["versionMatch"].Value<bool>();
    if(data["forceUpdate"]?.Type==JTokenType.Boolean)config.ForceUpdate=data["forceUpdate"].Value<bool>();
    if(data["whetherRetain"]?.Type==JTokenType.Boolean)config.WhetherRetain=data["whetherRetain"].Value<bool>();
    if(data["showBtnFlag"]?.Type==JTokenType.Boolean)config.ShowBtnFlag=data["showBtnFlag"].Value<bool>();
    if(data["adjustToken"]?.Type==JTokenType.String)config.AdjustToken=data["adjustToken"].Value<string>().Trim();
    return true;
   }catch(Exception){config=null;return false;}
  }
  public static double RetryDelay(int failureIndex,double random){return Math.Min(2000*Math.Pow(2,Math.Min(Math.Max(0,failureIndex),4)),30000)*(.8+.4*Math.Max(0,Math.Min(1,random)))/1000;}
 }
 public delegate IEnumerator UserConfigFetch(string body,Action<CountryHttpResult> complete);
 public sealed class UserConfigOptions {
  public string localVersion;
  public bool requireAdjustToken;
  public Func<string> apiCountryCode,deviceLanguage;
  public Func<IEnumerator> refreshCountry;
  public UserConfigFetch fetch;
  public Func<string,bool> initializeAdjust;
  public Func<double> now=()=>Time.realtimeSinceStartup;
  public Func<double> random=()=>UnityEngine.Random.value;
 }
 public sealed class UserConfigRunner {
  readonly UserConfigOptions options;
  int retryCount;
  public UserConfigData Data{get;private set;}
  public bool InFlight{get;private set;}
  public bool Complete{get;private set;}
  public bool Received{get;private set;}
  public bool Background{get;private set;}
  public int AttemptCount{get;private set;}
  public int RequestCount{get;private set;}
  public double? RetryAt{get;private set;}
  public string LastError{get;private set;}
  public event Action Changed;
  public bool RetryDue=>!Complete&&!InFlight&&!Background&&RetryAt.HasValue&&options.now()>=RetryAt.Value;
  public UserConfigRunner(UserConfigOptions options){this.options=options;Data=UserConfigData.Defaults(options.localVersion);}
  public void SetBackground(bool value){if(Background==value)return;Background=value;RetryAt=null;if(!value&&!Complete&&!InFlight)RetryAt=options.now();}
  public IEnumerator Attempt(){
   if(InFlight||Complete)yield break;InFlight=true;RetryAt=null;AttemptCount++;LastError=null;
   try{
    if(!Received||(options.requireAdjustToken&&!Data.HasAdjustToken)){
     string country=options.apiCountryCode?.Invoke();
     // The startup getCity round has already completed. Do not immediately duplicate a failed round.
     if(string.IsNullOrEmpty(country)&&AttemptCount>1&&options.refreshCountry!=null){yield return options.refreshCountry();country=options.apiCountryCode?.Invoke();}
     string body=UserConfigRules.RequestBody(options.localVersion,country,options.deviceLanguage?.Invoke());
     if(body==""||options.fetch==null){LastError="A successful getCity countryCode is required before user/config/get.";yield break;}
     RequestCount++;CountryHttpResult response=null;yield return options.fetch(body,result=>response=result);
     UserConfigData data;if(!UserConfigRules.TryResponse(response,options.localVersion,out data)){LastError=response?.error??"Invalid user/config/get response.";yield break;}
     bool changed=!Data.SameAs(data);Data=data;Received=true;
     if(changed&&Changed!=null)foreach(Action listener in Changed.GetInvocationList())try{listener();}catch(Exception){ }
    }
    if(options.requireAdjustToken&&!Data.HasAdjustToken){LastError="Startup config did not provide a valid Adjust token.";yield break;}
    if(options.initializeAdjust!=null){bool ready=false;try{ready=options.initializeAdjust(Data.AdjustToken);}catch(Exception){ }if(!ready){LastError="Startup SDK initialization is pending.";yield break;}}
    Complete=true;retryCount=0;
   }finally{InFlight=false;if(!Complete&&!Background)RetryAt=options.now()+UserConfigRules.RetryDelay(retryCount++,options.random());}
  }
 }
}
