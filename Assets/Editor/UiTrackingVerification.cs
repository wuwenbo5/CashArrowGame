using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using ArrowReplica;

public static class UiTrackingVerification {
 static void Drain(IEnumerator work){int guard=0;while(work.MoveNext()){if(++guard>1000)throw new Exception("UI event verification stalled");if(work.Current is IEnumerator child)Drain(child);}}
 static IEnumerator Code(Action<string> done,string code){yield return null;done(code);}
 static IEnumerator Response(Action<CountryHttpResult> done,int status=200,int code=200){done(new CountryHttpResult{status=status,body="{\"code\":"+code+",\"data\":{}}"});yield break;}
 static Button Button(Transform root,string name){var go=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));go.transform.SetParent(root,false);var button=go.GetComponent<Button>();button.targetGraphic=go.GetComponent<Image>();return button;}
 public static void Run(Action<bool,string> check){
  var native=JObject.Parse("{\"androidId\":\"native-id\",\"androidImei\":\"adjust-adid\",\"gaid\":\"google-adid\",\"mSource\":\"Meta\",\"mAccountId\":\"media-account\",\"mPlanId\":\"plan\",\"adId\":\"unused\",\"accountId\":\"unused\",\"extra\":{}}");
  var state=new UiGameState{Level=7,Coin=123.456,RemainingTime=65.9};long time=1700000000000;
  var click=UiTrackingRules.Button("CashView","Confirm",state,time);
  var body=JObject.Parse(UiTrackingRules.Body(click,native,"server-user"));
  check(body["pageCode"].Value<string>()=="CashView"&&body["buttonCode"].Value<string>()=="CashView_Confirm"&&body["deviceTime"].Value<long>()==time,"button tracking uses canonical page English qualified label and interaction millisecond timestamp");
  check(body["userCode"].Value<string>()=="server-user"&&body["androidId"].Value<string>()=="native-id"&&body["androidImei"].Value<string>()=="adjust-adid"&&body["gaid"].Value<string>()=="google-adid","button tracking includes server userCode native device IDs and available GAID");
  check(body["mSource"].Value<string>()=="Meta"&&body["mAccountId"].Value<string>()=="media-account"&&body["mPlanId"].Value<string>()=="plan","both UI endpoints include the same normalized attribution group");
  check(body["countryCode"]==null&&body["appLanguage"]==null&&body["adId"]==null&&body["accountId"]==null&&body["extra"]==null&&body["fromSource"]==null&&body["type"]==null,"button endpoint does not inherit unrelated home registration or page-only fields");
  check(body["currentCoin"].Value<double>()==123.46&&body["currentLevel"].Value<int>()==7&&body["currentRemainingTime"]==null,"cash events send raw balance rounded to two decimals and level but no gameplay remaining time");
  var already=UiTrackingRules.Button("UpdatePrompt","UpdatePrompt_Later",state,time);check(already.ButtonCode=="UpdatePrompt_Later","button prefixes are not duplicated for explicit reference labels");
  var longClick=UiTrackingRules.Button(new string('p',110),new string('b',130),state,time);check(longClick.PageCode.Length==100&&longClick.ButtonCode.Length==100,"page and qualified button codes respect backend length limits");
  foreach(string page in new[]{"SettingView","ThemeView","PriceView","DebugView","SurpriseView","SupportView","ReviveView","WinView","UI_RenWu","GameShellView","WebGameView"})check(UiTrackingRules.Button(page,"Back",state,time)==null,"reference button exclusion "+page);
  var exposure=UiTrackingRules.Exposure("CashWait","CashView",1,state,time);body=JObject.Parse(UiTrackingRules.Body(exposure,native,"server-user"));
  check(body["pageCode"].Value<string>()=="CashWait"&&body["fromSource"].Value<string>()=="CashView"&&body["type"].Value<int>()==1&&body["buttonCode"]==null,"CashWait entry uses page-exposure from CashView with numeric type one and no button field");
  body=JObject.Parse(UiTrackingRules.Body(UiTrackingRules.Exposure("GameScene","",null,state,time),native,"server-user"));
  check(body["fromSource"]==null&&body["type"]==null&&body["currentRemainingTime"].Value<int>()==65,"optional page fields are omitted and a real gameplay timer would use whole seconds");
  body=JObject.Parse(UiTrackingRules.Body(UiTrackingRules.Exposure("SettingView","",null,null,time),new JObject{{"androidId","id"}},"user"));
  check(body["currentLevel"]==null&&body["currentCoin"]==null&&body["currentRemainingTime"]==null&&body["gaid"]==null&&body["mPlanId"]==null,"pre-game and unavailable optional state fields remain absent rather than fabricated");
  check(UiTrackingRules.Exposure("Toast","",null,state,time)==null&&UiTrackingRules.Exposure("CashWait","",3,state,time)==null,"Toast does not dilute exposure data and invalid exposure types are rejected");
  check(UiTrackingRules.Body(click,native,"")==""&&UiTrackingRules.Body(click,native,new string('u',17))==""&&UiTrackingRules.Body(click,new JObject(),"user")=="","missing server userCode oversized userCode or both missing device IDs prevent malformed UI requests");
  check(UiTrackingRules.Body(click,new JObject{{"androidImei","adid"}},"user")!="","Adjust adid can satisfy the backend alternative device identifier when Android ID is unavailable");
  check(UiTrackingRules.Success(new CountryHttpResult{status=200,body="{\"code\":200}"})&&!UiTrackingRules.Success(new CountryHttpResult{status=200,body="{\"code\":400}"})&&!UiTrackingRules.Success(new CountryHttpResult{status=403,body="{\"code\":200}"})&&!UiTrackingRules.Success(new CountryHttpResult{status=200,body="broken"}),"UI endpoint success requires HTTP200 and numeric business code200");

  int registrations=0,sends=0;string cached="";bool foreground=true;var sent=new List<JObject>();
  var options=new UiTrackOptions{ensureUserCode=done=>{if(cached==""){registrations++;cached="server-user";}return Code(done,cached);},native=()=>native,foreground=()=>foreground,fetch=(endpoint,json,done)=>{sends++;sent.Add(JObject.Parse(json));return Response(done);}};
  var dispatcher=new UiTrackDispatcher(options);dispatcher.Enqueue(click);dispatcher.Enqueue(exposure);var flush=dispatcher.Flush();check(flush.MoveNext()&&dispatcher.Busy&&sends==0,"UI events wait for shared home userCode resolution before POST");
  check(!dispatcher.Flush().MoveNext(),"concurrent UI flush calls cannot duplicate queued requests");
  Drain((IEnumerator)flush.Current);Drain(flush);check(sends==2&&registrations==1&&dispatcher.Sent==2&&dispatcher.Pending==0,"queued click and exposure share registration and each send exactly once");
  check(sent[0]["pageCode"].Value<string>()=="CashView"&&sent[1]["pageCode"].Value<string>()=="CashWait","queued UI requests preserve event ordering");
  state.Coin=999;state.Level=99;check(sent[0]["currentCoin"].Value<double>()==123.46&&sent[0]["currentLevel"].Value<int>()==7,"queued events retain their interaction state when later UI changes the game state");
  foreground=false;dispatcher.Enqueue(click);flush=dispatcher.Flush();check(flush.MoveNext()&&sends==2,"backgrounded UI events wait without starting new HTTP");foreground=true;Drain(flush);check(sends==3,"foreground resumes the pending UI event once");
  options.ensureUserCode=done=>Code(done,"");dispatcher.Enqueue(click);Drain(dispatcher.Flush());check(sends==3&&dispatcher.Dropped==1,"failed registration drops malformed UI reporting instead of sending an empty userCode or generating one");
  options.ensureUserCode=done=>Code(done,"user");options.fetch=(endpoint,json,done)=>{sends++;return Response(done,200,500);};dispatcher.Enqueue(click);Drain(dispatcher.Flush());Drain(dispatcher.Flush());check(sends==4&&dispatcher.Failed==1,"business tracking failure does not retry a click or block later gameplay");
  var bounded=new UiTrackDispatcher(options);for(int i=0;i<UiTrackDispatcher.Capacity+10;i++)bounded.Enqueue(click);check(bounded.Pending==256&&bounded.Dropped==10,"pending startup UI telemetry has a bounded in-memory queue");

  var appGo=new GameObject("UiTrackingVerification");var app=appGo.AddComponent<GameApp>();app.Save=new SaveData{stage=3,gold=12.345f};typeof(GameApp).GetField("gameplayStarted",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(app,true);
  var events=new List<UiTrackEvent>();UiEventService.VerificationObserver=value=>events.Add(value);
  GameObject cash=null,fee=null;
  try{
   cash=new GameObject("Cash",typeof(RectTransform));TrackedUiPage.Show(cash,app,"CashView","GameScene");
   var confirm=Button(cash.transform,"Confirm");TrackedUiButton.Bind(confirm,()=>{app.Save.gold=999;UnityEngine.Object.DestroyImmediate(cash);cash=null;fee=new GameObject("Fee",typeof(RectTransform));TrackedUiPage.Show(fee,app,"CashFee","CashView");return true;},"Confirm");confirm.onClick.Invoke();
   check(events.Count==3&&events[2].PageCode=="CashView"&&events[2].ButtonCode=="CashView_Confirm"&&Math.Abs(events[2].Coin.Value-12.345f)<.0001,"a navigating button keeps its original page and balance after its UI is destroyed");
   var rejected=Button(fee.transform,"Rejected");TrackedUiButton.Bind(rejected,()=>false,"Pay Now");int before=events.Count;rejected.onClick.Invoke();check(events.Count==before,"rejected business callbacks do not emit a successful button event");
   int actions=0;var back=Button(fee.transform,"Back");TrackedUiButton.Bind(back,()=>{actions++;return true;},"Back");back.onClick.Invoke();back.onClick.Invoke();check(actions==1&&events.Count==before+1,"repeated taps of one button within a second do not duplicate action or telemetry");
   var disabled=Button(fee.transform,"Disabled");disabled.interactable=false;TrackedUiButton.Bind(disabled,()=>{actions++;return true;},"Disabled");disabled.onClick.Invoke();check(actions==1,"disabled buttons cannot emit UI telemetry through a programmatic click");
   check(UiEventService.Snapshot(app).RemainingTime==null,"the arrow game's absent level timer is never replaced with payment countdown or zero");
   var waitGo=new GameObject("CheckoutTrackingVerification");var wait=waitGo.AddComponent<WithdrawWaitView>();
   typeof(WithdrawWaitView).GetField("app",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(wait,app);
   typeof(WithdrawWaitView).GetField("methods",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(wait,new[]{new WithdrawApi.PaymentMethodData{paymentCode="paypal"}});
   typeof(WithdrawWaitView).GetField("selected",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(wait,0);
   typeof(WithdrawWaitView).GetField("checkoutOpen",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(wait,true);
   check(!(bool)typeof(WithdrawWaitView).GetMethod("OnPay",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(wait,null),"an already open checkout cannot create another pay click or order");
   var resume=typeof(WithdrawWaitView).GetMethod("CheckoutForeground",BindingFlags.Instance|BindingFlags.NonPublic);before=events.Count;
   resume.Invoke(wait,new object[]{false});resume.Invoke(wait,new object[]{true});resume.Invoke(wait,new object[]{true});
   check(events.Count==before+1&&events[events.Count-1].PageCode=="CashWait"&&events[events.Count-1].FromSource=="PayWebViewActivity"&&events[events.Count-1].Type==1,"checkout pause and focus callbacks produce one return exposure without opening a browser or creating an order");
   UnityEngine.Object.DestroyImmediate(waitGo);

  }finally{UiEventService.VerificationObserver=null;if(cash)UnityEngine.Object.DestroyImmediate(cash);if(fee)UnityEngine.Object.DestroyImmediate(fee);typeof(GameApp).GetField("gameplayStarted",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(app,false);UnityEngine.Object.DestroyImmediate(appGo);}
  var create=typeof(UiEventService).GetMethod("CreateRequest",BindingFlags.NonPublic|BindingFlags.Static);
  using(var request=(UnityWebRequest)create.Invoke(null,new object[]{ApiEnvironment.Url("track/button-click"),"{}"})){
   check(request.method=="POST"&&request.timeout==5&&request.GetRequestHeader("Content-Type")=="application/json"&&request.GetRequestHeader("X-Api-Key")==WithdrawApi.API_KEY&&request.GetRequestHeader("X-Session-Id")==LaunchSession.Id,"UI HTTP transport uses JSON POST common API key launch session and five second timeout without transmitting test data");
  }
 }
}
