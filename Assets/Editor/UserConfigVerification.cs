using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text;
using ArrowReplica;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

public static class UserConfigVerification {
 public static void CompileAndroid(){
  string output=System.IO.Path.GetFullPath("validation/user-config-android-scripts");System.IO.Directory.CreateDirectory(output);
  var settings=new UnityEditor.Build.Player.ScriptCompilationSettings{group=UnityEditor.BuildTargetGroup.Android,target=UnityEditor.BuildTarget.Android,options=UnityEditor.Build.Player.ScriptCompilationOptions.None};
  var result=UnityEditor.Build.Player.PlayerBuildInterface.CompilePlayerScripts(settings,output);
  if(result.assemblies==null||result.assemblies.Count==0)throw new Exception("Android player scripts did not compile");
  System.IO.File.WriteAllText("validation/user-config-android-scripts.txt",string.Join("\n",result.assemblies));Debug.Log("USER_CONFIG_ANDROID_SCRIPTS_PASS "+result.assemblies.Count);
 }
 static void Drain(IEnumerator flow){while(flow.MoveNext())if(flow.Current is IEnumerator child)Drain(child);}
 static IEnumerator Reply(CountryHttpResult value,Action<CountryHttpResult> done){yield return null;done(value);}
 static IEnumerator Do(Action action){action();yield break;}
 static CountryHttpResult Response(string data){return new CountryHttpResult{status=200,body="{\"code\":200,\"data\":"+data+"}"};}
 public static void Run(Action<bool,string> check){
  var defaults=UserConfigData.Defaults(" 1.0.15 ");
  check(defaults.CurrentVersion=="1.0.15"&&defaults.VersionMatch&&!defaults.ForceUpdate&&defaults.WhetherRetain&&!defaults.ShowBtnFlag&&defaults.AdjustToken=="","startup config has reference defaults without a disk cache or SDK token");
  var body=JObject.Parse(UserConfigRules.RequestBody("1.0.15","in","id"));check(body["appVersion"].Value<string>()=="1.0.15"&&body["countryCode"].Value<string>()=="IN"&&body["appLanguage"].Value<string>()=="id","startup config sends local version API country and current device language");
  check(UserConfigRules.RequestBody("1","","en")=="","startup config cannot serialize a device fallback as a successful API country");
  UserConfigData data;
  check(UserConfigRules.TryResponse(Response("{}"),"1.0.15",out data)&&data.SameAs(defaults),"missing startup config fields use full reference defaults");
  check(UserConfigRules.TryResponse(Response("{\"currentVersion\":\" 2.0.0 \",\"versionMatch\":false,\"whetherRetain\":false,\"showBtnFlag\":true,\"adjustToken\":\" abcDEF123456 \"}"),"1.0.15",out data)&&data.CurrentVersion=="2.0.0"&&data.UpdateMode==StartupUpdateMode.Optional&&!data.WhetherRetain&&data.ShowBtnFlag&&data.HasAdjustToken,"startup config applies typed booleans and normalized version and token");
  check(UserConfigRules.TryResponse(Response("{\"versionMatch\":true,\"forceUpdate\":true}"),"1",out data)&&data.UpdateMode==StartupUpdateMode.Force,"force update takes priority over a matching version");
  check(UserConfigRules.TryResponse(Response("{\"versionMatch\":\"false\",\"forceUpdate\":1,\"whetherRetain\":null,\"showBtnFlag\":\"true\",\"adjustToken\":100}"),"1.0.15",out data)&&data.SameAs(defaults),"startup config ignores string numeric and null boolean substitutes");
  foreach(var invalid in new[]{new CountryHttpResult{status=403,body=Response("{}").body},new CountryHttpResult{status=200,body="{}"},new CountryHttpResult{status=200,body="{\"code\":500,\"data\":{}}"},new CountryHttpResult{status=200,body="{\"code\":200,\"data\":[]}"},new CountryHttpResult{status=200,body="invalid"},new CountryHttpResult{error="timeout"}})
   check(!UserConfigRules.TryResponse(invalid,"1",out data),"startup config rejects HTTP business shape and timeout failures");
  int requests=0,changes=0;string sent="";double now=0;
  var options=new UserConfigOptions{localVersion="1.0.15",apiCountryCode=()=>"IN",deviceLanguage=()=>"id",now=()=>now,random=()=>.5,fetch=(json,done)=>{requests++;sent=json;return Reply(Response("{\"currentVersion\":\"9.9.9\",\"showBtnFlag\":true}"),done);}};
  var runner=new UserConfigRunner(options);runner.Changed+=()=>changes++;var first=runner.Attempt();
  check(first.MoveNext()&&requests==1&&runner.InFlight,"startup POST is initiated as soon as the successful getCity callback begins the first attempt");
  check(!runner.Attempt().MoveNext()&&requests==1,"concurrent startup config initialization does not duplicate the session request");
  Drain((IEnumerator)first.Current);Drain(first);check(runner.Complete&&runner.Received&&changes==1&&runner.Data.ShowBtnFlag&&JObject.Parse(sent)["appVersion"].Value<string>()=="1.0.15","startup config notifies consumers while preserving the actual installed version");
  Drain(runner.Attempt());check(requests==1,"successful startup config is fetched once per launch session");
  var nextLaunch=new UserConfigRunner(options);Drain(nextLaunch.Attempt());check(requests==2,"a new launch does not reuse the previous user config response");

  int countryRefresh=0,posts=0;string country="";var gated=new UserConfigRunner(new UserConfigOptions{localVersion="1",apiCountryCode=()=>country,deviceLanguage=()=>"en",now=()=>now,random=()=>.5,refreshCountry=()=>Do(()=>{countryRefresh++;country="SG";}),fetch=(json,done)=>{posts++;return Reply(Response("{}"),done);}});
  Drain(gated.Attempt());check(posts==0&&countryRefresh==0&&gated.RetryAt==2,"a failed first getCity round waits for backoff rather than POSTing device fallback or immediately repeating getCity");
  now=2;check(gated.RetryDue,"startup retry becomes eligible after the first foreground backoff");Drain(gated.Attempt());check(countryRefresh==1&&posts==1&&gated.Complete,"startup retry refreshes getCity and POSTs immediately after a successful API country result");
  now=0;var failing=new UserConfigRunner(new UserConfigOptions{localVersion="1",apiCountryCode=()=>"US",deviceLanguage=()=>"en",now=()=>now,random=()=>.5,fetch=(json,done)=>Reply(new CountryHttpResult{error="timeout"},done)});
  Drain(failing.Attempt());check(failing.RetryAt==2&&!failing.Data.ShowBtnFlag&&failing.Data.WhetherRetain,"first request failure leaves default switches and schedules two second retry");now=2;Drain(failing.Attempt());check(failing.RetryAt==6,"second startup failure uses a four second backoff");
  failing.SetBackground(true);now=100;check(!failing.RetryDue&&!failing.RetryAt.HasValue,"startup retries are cancelled while the application is in the background");failing.SetBackground(false);check(failing.RetryDue,"returning to foreground permits an immediate retry");
  check(Math.Abs(UserConfigRules.RetryDelay(0,0)-1.6)<.001&&Math.Abs(UserConfigRules.RetryDelay(0,1)-2.4)<.001&&UserConfigRules.RetryDelay(100,.5)==30,"startup retries use bounded reference backoff and jitter");
  int sdkCalls=0,sdkPosts=0;
  var sdk=new UserConfigRunner(new UserConfigOptions{localVersion="1",requireAdjustToken=true,apiCountryCode=()=>"IN",deviceLanguage=()=>"en",now=()=>now,random=()=>.5,fetch=(json,done)=>{sdkPosts++;return Reply(Response("{\"adjustToken\":\"abcDEF123456\"}"),done);},initializeAdjust=token=>++sdkCalls>=2});Drain(sdk.Attempt());check(!sdk.Complete&&sdk.Received&&sdkPosts==1,"startup config waits for a registered asynchronous SDK initializer");Drain(sdk.Attempt());check(sdk.Complete&&sdkPosts==1&&sdkCalls==2,"pending SDK initialization retries without refetching a valid token");
  int tokenPosts=0;
  var token=new UserConfigRunner(new UserConfigOptions{localVersion="1",requireAdjustToken=true,apiCountryCode=()=>"IN",deviceLanguage=()=>"hi",now=()=>now,random=()=>.5,fetch=(json,done)=>{tokenPosts++;return Reply(tokenPosts==1?Response("{\"showBtnFlag\":true}"):new CountryHttpResult{error="network"},done);}});Drain(token.Attempt());Drain(token.Attempt());check(!token.Complete&&tokenPosts==2&&token.Data.ShowBtnFlag,"Android missing token refetches config but a later failure retains previously received switches");

  var create=typeof(UserConfigService).GetMethod("CreateRequest",BindingFlags.Static|BindingFlags.NonPublic);
  using(var request=(UnityWebRequest)create.Invoke(null,new object[]{ApiEnvironment.TestBaseUrl+"user/config/get",body.ToString(),"12345678901234567890123456789012"})){
   check(request.method=="POST"&&request.timeout==5&&Encoding.UTF8.GetString(request.uploadHandler.data)==body.ToString(),"startup request is JSON POST with a five second timeout and unchanged body");
   check(request.GetRequestHeader("Content-Type")=="application/json"&&request.GetRequestHeader("X-Api-Key")==WithdrawApi.API_KEY&&request.GetRequestHeader("X-Session-Id").Length==32,"startup request uses the decoded reference API key and a launch session header");
   check(request.GetRequestHeader("Cache-Control").Contains("no-store")&&request.GetRequestHeader("Pragma")=="no-cache","startup request explicitly disables HTTP cache reuse");
  }
  var go=new GameObject("UpdatePromptVerification");var app=go.AddComponent<GameApp>();app.Ui=new OriginalUi();app.Canvas=new GameObject("TestCanvas",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();app.Canvas.transform.SetParent(go.transform,false);
  int closed=0,storeOpened=0;var prompt=UpdatePromptView.Show(app,"2.0.0",false,()=>closed++,()=>storeOpened++);
  check(prompt.LaterVisible&&prompt.GetComponentsInChildren<UnityEngine.UI.Button>(true).Length==2,"optional update offers Later and Update actions");check(prompt.TryClose()&&closed==1&&storeOpened==0,"optional update dismissal continues without opening the store");
  prompt=UpdatePromptView.Show(app,"2.0.0",false,()=>closed++,()=>storeOpened++);prompt.RequireUpdate();check(prompt.IsForced&&!prompt.LaterVisible&&!prompt.TryClose(),"later strong config upgrades an existing optional prompt to non dismissable");prompt.OpenStore();prompt.OpenStore();check(storeOpened==1&&prompt.gameObject.activeSelf,"forced update keeps its blocker after opening the store and debounces repeat taps");
  prompt.SendMessage("OnDestroy");UnityEngine.Object.DestroyImmediate(prompt.gameObject);check(closed==2,"update prompt disposal notifies its owner once");
  app.Main=app.Ui.Build("uiarrowescapegamepanel",app.Canvas.transform);var service=go.AddComponent<UserConfigService>();typeof(GameApp).GetProperty("UserConfig").SetValue(app,service);typeof(GameApp).GetField("gameplayStarted",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(app,true);app.ApplyStartupConfig();
  check(!OriginalUi.Find(app.Main.transform,"m_btnWithdraw").gameObject.activeSelf&&!OriginalUi.Find(app.Main.transform,"m_rectWithdrawTipBg").gameObject.activeSelf,"startup default hides both home withdrawal button and its bubble");
  var enabled=new UserConfigRunner(options);Drain(enabled.Attempt());typeof(UserConfigService).GetField("runner",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(service,enabled);app.ApplyStartupConfig();check(OriginalUi.Find(app.Main.transform,"m_btnWithdraw").gameObject.activeSelf&&OriginalUi.Find(app.Main.transform,"m_rectWithdrawTipBg").gameObject.activeSelf,"successful showBtnFlag enables both home withdrawal entry surfaces");
  typeof(GameApp).GetField("gameplayStarted",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(app,false);UnityEngine.Object.DestroyImmediate(go);
 }
}
