using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ArrowReplica {
 public sealed class UiGameState {
  public int? Level;
  public double? Coin,RemainingTime;
 }
 public sealed class UiTrackEvent {
  public string Endpoint{get;internal set;}
  public string PageCode{get;internal set;}
  public string ButtonCode{get;internal set;}
  public string FromSource{get;internal set;}
  public int? Type{get;internal set;}
  public int? Level{get;internal set;}
  public double? Coin{get;internal set;}
  public double? RemainingTime{get;internal set;}
  public long DeviceTime{get;internal set;}
 }
 public static class UiTrackingRules {
  static readonly HashSet<string> excludedButtons=new HashSet<string>{"SettingView","ThemeView","PriceView","DebugView","SurpriseView","SupportView","ReviveView","WinView","UI_RenWu","GameShellView","WebGameView"};
  static readonly HashSet<string> cashPages=new HashSet<string>{"CashView","CashAccount","CashConfirm","CashFee","CashWait","PayWebViewActivity","CashSuccess","CashFail","CashTips"};
  static string Clip(string text,int limit)=>HomeExposureRules.Clip(text,limit);
  public static bool ButtonEnabled(string page)=>!excludedButtons.Contains(page??"");
  public static bool IsCashPage(string page)=>cashPages.Contains(page??"");
  static UiTrackEvent Create(string page,UiGameState state,long time){
   page=Clip(page,100);if(page=="")page="unknown";
   return new UiTrackEvent{PageCode=page,DeviceTime=time,Level=state?.Level,Coin=state?.Coin,RemainingTime=IsCashPage(page)?null:state?.RemainingTime};
  }
  public static UiTrackEvent Button(string page,string button,UiGameState state,long time){
   if(!ButtonEnabled(page))return null;
   var value=Create(page,state,time);value.Endpoint="button-click";
   string name=(button??"").Trim();if(name=="")name="unknown";
   string prefix=value.PageCode+"_";value.ButtonCode=Clip(name.StartsWith(prefix,StringComparison.Ordinal)?name:prefix+name,100);return value;
  }
  public static UiTrackEvent Exposure(string page,string from,int? type,UiGameState state,long time){
   if(page=="Toast"||(type.HasValue&&type!=1&&type!=2))return null;
   var value=Create(page,state,time);value.Endpoint="page-exposure";value.FromSource=Clip(from,100);value.Type=type;return value;
  }
  static void Add(JObject body,JObject native,string name,int max){
   if(native?[name]?.Type!=JTokenType.String)return;
   string text=Clip(native[name].Value<string>(),max);if(text!="")body[name]=text;
  }
  public static string Body(UiTrackEvent value,JObject native,string userCode){
   userCode=(userCode??"").Trim();
   if(value==null||userCode.Length==0||userCode.Length>16||userCode=="null"||userCode=="undefined")return "";
   var body=new JObject{{"deviceTime",value.DeviceTime},{"userCode",userCode},{"pageCode",value.PageCode}};
   foreach(string key in new[]{"androidId","androidImei","gaid"})Add(body,native,key,64);
   foreach(string key in new[]{"mSource","mAccountId","mPlanId"})Add(body,native,key,128);
   if(body["androidId"]==null&&body["androidImei"]==null)return "";
   if(value.Endpoint=="button-click")body["buttonCode"]=value.ButtonCode;
   else if(value.Endpoint=="page-exposure"){
    if(!string.IsNullOrEmpty(value.FromSource))body["fromSource"]=value.FromSource;
    if(value.Type.HasValue)body["type"]=value.Type.Value;
   }else return "";
   if(value.Level>0)body["currentLevel"]=value.Level.Value;
   if(value.Coin.HasValue&&Finite(value.Coin.Value)&&value.Coin>=0)body["currentCoin"]=Math.Floor(value.Coin.Value*100+.5)/100;
   if(!IsCashPage(value.PageCode)&&value.RemainingTime.HasValue&&Finite(value.RemainingTime.Value)&&value.RemainingTime>=0)body["currentRemainingTime"]=Math.Floor(value.RemainingTime.Value);
   return body.ToString(Formatting.None);
  }
  static bool Finite(double value)=>!double.IsNaN(value)&&!double.IsInfinity(value);
  public static bool Success(CountryHttpResult result){
   if(result==null||result.status!=200||!string.IsNullOrEmpty(result.error)||string.IsNullOrWhiteSpace(result.body)||result.body.Length>1024*1024)return false;
   try{var body=JObject.Parse(result.body);return body["code"]?.Type==JTokenType.Integer&&body["code"].Value<int>()==200;}catch{return false;}
  }
 }
 public delegate IEnumerator UiTrackFetch(string endpoint,string body,Action<CountryHttpResult> done);
 public sealed class UiTrackOptions {
  public Func<Action<string>,IEnumerator> ensureUserCode;
  public Func<JObject> native;
  public Func<bool> foreground=()=>true;
  public UiTrackFetch fetch;
 }
 public sealed class UiTrackDispatcher {
  public const int Capacity=256;
  readonly Queue<UiTrackEvent> pending=new Queue<UiTrackEvent>();
  readonly UiTrackOptions options;
  public bool Busy{get;private set;}
  public int Pending=>pending.Count;
  public int Sent{get;private set;}
  public int Failed{get;private set;}
  public int Dropped{get;private set;}
  public UiTrackDispatcher(UiTrackOptions options){this.options=options;}
  public bool Enqueue(UiTrackEvent value){if(value==null)return false;if(pending.Count>=Capacity){Dropped++;return false;}pending.Enqueue(value);return true;}
  public IEnumerator Flush(){
   if(Busy)yield break;Busy=true;
   try{while(pending.Count>0){
    while(!options.foreground())yield return null;
    var value=pending.Dequeue();string code="";yield return options.ensureUserCode(v=>code=v);
    while(!options.foreground())yield return null;
    string body=UiTrackingRules.Body(value,options.native(),code);
    if(body==""||options.fetch==null){Dropped++;continue;}
    CountryHttpResult response=null;yield return options.fetch(value.Endpoint,body,v=>response=v);Sent++;
    if(!UiTrackingRules.Success(response))Failed++;
   }}finally{Busy=false;}
  }
 }
}
