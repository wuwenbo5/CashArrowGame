using System;
using System.Collections;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ArrowReplica {
 public static class LaunchSession {
  static string id;
  public static string Id=>id??(id=Guid.NewGuid().ToString("N"));
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset(){id=null;}
 }
 public static class HomeExposureRules {
  public static string Clip(string value,int limit=64){string clean=(value??"").Trim();return clean=="null"||clean=="undefined"||clean=="(null)"?"":clean.Length>limit?clean.Substring(0,limit):clean;}
  public static JObject Snapshot(string value){try{return JObject.Parse(value??"{}");}catch{return new JObject();}}
  static string Field(JObject value,string key)=>value?[key]?.Type==JTokenType.String?value[key].Value<string>():"";
  static void Add(JObject body,string name,string value,int limit=64){value=Clip(value,limit);if(value!="")body[name]=value;}
  public static string Body(JObject native,string country,string language,string accountFallback,string cachedCode,long milliseconds){
   var body=new JObject{{"deviceTime",milliseconds}};
   foreach(string key in new[]{"androidId","androidImei","adId","gaid"})Add(body,key,Field(native,key));
   Add(body,"accountId",string.IsNullOrEmpty(Field(native,"accountId"))?accountFallback:Field(native,"accountId"));
   Add(body,"countryCode",country,10);Add(body,"appLanguage",language,16);Add(body,"userCode",cachedCode,16);
   foreach(string key in new[]{"mSource","mAccountId","mPlanId"})Add(body,key,Field(native,key),key=="mPlanId"?64:128);
   if(body["mPlanId"]!=null)body["planId"]=body["mPlanId"].DeepClone();
   var extra=native?["extra"] as JObject;
   body["extra"]=extra!=null&&extra.ToString(Formatting.None).Length<=4096?extra.DeepClone():new JObject();
   return body["androidId"]==null&&body["androidImei"]==null?"":body.ToString(Formatting.None);
  }
  public static string UserCode(CountryHttpResult result){
   if(result==null||result.status!=200||!string.IsNullOrEmpty(result.error)||string.IsNullOrEmpty(result.body)||result.body.Length>1024*1024)return "";
   try{var value=JObject.Parse(result.body);if(value["code"]?.Type!=JTokenType.Integer||value["code"].Value<int>()!=200)return "";
    var code=value["data"]?["userCode"];if(code==null||(code.Type!=JTokenType.String&&code.Type!=JTokenType.Integer))return "";
    string text=code.ToString().Trim();return text.Length>0&&text.Length<=16?text:"";
   }catch{return "";}
  }
 }
 public sealed class HomeExposureOptions {
  public Func<JObject> native;
  public Func<string> country,language,accountFallback,readCode;
  public Action<string> saveCode;
  public Func<bool> foreground=()=>true;
  public Func<double> now=()=>Time.realtimeSinceStartup;
  public Func<long> milliseconds=()=>DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
  public UserConfigFetch fetch;
  public double attributionWaitSeconds=20,gaidWaitSeconds=.6;
 }
 public sealed class HomeExposureRunner {
  readonly HomeExposureOptions options;
  public bool Started{get;private set;}
  public bool Finished{get;private set;}
  public int RequestCount{get;private set;}
  public string LastError{get;private set;}
  public HomeExposureRunner(HomeExposureOptions options){this.options=options;}
  public IEnumerator Attempt(){
   if(Started)yield break;Started=true;
   try{
    double deadline=options.now()+options.attributionWaitSeconds;JObject data;
    do{data=options.native()??new JObject();if(data["settled"]?.Value<bool>()==true||options.now()>=deadline)break;yield return new WaitForSecondsRealtime(.1f);}while(true);
    double gaidDeadline=options.now()+options.gaidWaitSeconds;
    while(string.IsNullOrEmpty(data["gaid"]?.Value<string>())&&data["gaidSettled"]?.Value<bool>()!=true&&options.now()<gaidDeadline){yield return new WaitForSecondsRealtime(.1f);data=options.native()??new JObject();}
    while(!options.foreground())yield return null;
    // Re-read immediately before serialization so callbacks received during a pause are included.
    data=options.native()??new JObject();
    string body=HomeExposureRules.Body(data,options.country(),options.language(),options.accountFallback(),options.readCode(),options.milliseconds());
    if(body==""||options.fetch==null){LastError="Home exposure has no native device identifier or transport.";yield break;}
    CountryHttpResult result=null;RequestCount++;yield return options.fetch(body,value=>result=value);
    string code=HomeExposureRules.UserCode(result);
    if(code!="")options.saveCode(code);else LastError="Home exposure did not return a valid userCode.";
   }finally{Finished=true;}
  }
 }
}
