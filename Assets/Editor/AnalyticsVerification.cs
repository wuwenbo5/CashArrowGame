using System;
using System.Collections;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEditor;
using ArrowReplica;

public static class AnalyticsVerification {
 static void Drain(IEnumerator flow){int guard=0;while(flow.MoveNext()){if(++guard>100)throw new Exception("Analytics verification did not terminate");if(flow.Current is IEnumerator child)Drain(child);}}
 static IEnumerator Reply(Action<CountryHttpResult> done,CountryHttpResult value){done(value);yield break;}
 public static void Run(Action<bool,string> check){
  var snapshot=JObject.Parse("{\"androidId\":\"native-id\",\"androidImei\":\"adjust-id\",\"adId\":\"adjust-id\",\"gaid\":\"google-id\",\"accountId\":\"solar-distinct\",\"mSource\":\"Meta\",\"mAccountId\":\"media-account\",\"mPlanId\":\"campaign\",\"settled\":true,\"gaidSettled\":true,\"extra\":{\"RAM\":\"8GB\",\"ROM\":\"128GB\"}}");
  var body=JObject.Parse(HomeExposureRules.Body(snapshot,"IN","id","fallback","server-user",1700000000000));
  check(body["androidId"].Value<string>()=="native-id"&&body["androidImei"].Value<string>()=="adjust-id"&&body["gaid"].Value<string>()=="google-id","home exposure keeps native Android Adjust and GAID identifiers distinct");
  check(body["mPlanId"].Value<string>()=="campaign"&&body["planId"].Value<string>()=="campaign"&&body["mAccountId"].Value<string>()=="media-account"&&body["accountId"].Value<string>()=="solar-distinct","home exposure includes normalized attribution and separate SDK account identity");
  check(body["deviceTime"].Value<long>()==1700000000000&&body["extra"]["RAM"].Value<string>()=="8GB"&&body["userCode"].Value<string>()=="server-user","home exposure sends millisecond time structured device extra and cached server userCode");
  var minimal=JObject.Parse(HomeExposureRules.Body(new JObject{{"androidId","id"}},"","en","fallback","",1));
  check(minimal["userCode"]==null&&minimal["gaid"]==null&&minimal["mPlanId"]==null&&minimal["countryCode"]==null,"missing attribution and userCode are omitted rather than fabricated");
  check(HomeExposureRules.Body(new JObject(),"US","en","account","",1)=="","native home registration cannot substitute a random identifier for absent Android IDs");
  check(HomeExposureRules.UserCode(new CountryHttpResult{status=200,body="{\"code\":200,\"data\":{\"userCode\":\"server\"}}"})=="server"&&HomeExposureRules.UserCode(new CountryHttpResult{status=403,body="{\"code\":200,\"data\":{\"userCode\":\"bad\"}}"})==""&&HomeExposureRules.UserCode(new CountryHttpResult{status=200,body="{\"code\":500}"})=="","home registration requires both HTTP and business success before caching userCode");
  check(HomeExposureRules.UserCode(new CountryHttpResult{status=200,body="{\"code\":200,\"data\":{\"userCode\":{}}}"})==""&&HomeExposureRules.UserCode(new CountryHttpResult{status=200,body="{\"code\":200,\"data\":{\"userCode\":\"12345678901234567\"}}"})=="","malformed or oversized registration userCode is rejected");
  double now=0;bool foreground=true;int posts=0;string saved="",sent="";JObject native=new JObject{{"androidId","id"}};
  var options=new HomeExposureOptions{native=()=>native,country=()=>"IN",language=()=>"en",accountFallback=()=>"fallback",readCode=()=>saved,saveCode=value=>saved=value,now=()=>now,foreground=()=>foreground,fetch=(json,done)=>{posts++;sent=json;return Reply(done,new CountryHttpResult{status=200,body="{\"code\":200,\"data\":{\"userCode\":\"registered\"}}"});}};
  var runner=new HomeExposureRunner(options);var waiting=runner.Attempt();check(waiting.MoveNext()&&runner.Started&&!runner.Finished&&posts==0,"home registration waits for processed attribution callbacks without blocking gameplay");
  check(!runner.Attempt().MoveNext()&&posts==0,"concurrent home registration callers share one launch attempt");
  native=snapshot;Drain(waiting);check(posts==1&&saved=="registered"&&JObject.Parse(sent)["mPlanId"].Value<string>()=="campaign"&&runner.Finished,"callback fields are serialized before the single home POST and successful userCode is cached");
  Drain(runner.Attempt());check(posts==1,"later callbacks scene changes and payment entry cannot repeat the home POST");
  var next=new HomeExposureRunner(options);Drain(next.Attempt());check(posts==2&&JObject.Parse(sent)["userCode"].Value<string>()=="registered","a fresh launch registers once even when a server userCode already exists");
  native=new JObject{{"androidId","id"},{"gaidSettled",true}};now=0;var timeout=new HomeExposureRunner(options);var flow=timeout.Attempt();flow.MoveNext();now=20;Drain(flow);check(posts==3&&JObject.Parse(sent)["mPlanId"]==null,"SDK timeout sends available fields without inventing paid or organic attribution");
  native=snapshot;foreground=false;var background=new HomeExposureRunner(options);flow=background.Attempt();check(flow.MoveNext()&&posts==3,"home exposure does not transmit while backgrounded");foreground=true;Drain(flow);check(posts==4,"foreground resumes the same pending home exposure");
  options.fetch=(json,done)=>{posts++;return Reply(done,new CountryHttpResult{error="timeout"});};var failure=new HomeExposureRunner(options);Drain(failure.Attempt());Drain(failure.Attempt());check(posts==5&&saved=="registered"&&failure.Finished,"failed home exposure retains cached userCode and does not resend within the launch");
  check(LaunchSession.Id.Length==32&&WithdrawApi.NewSessionId()==LaunchSession.Id,"configuration home registration payment and support share the launch session identifier");

  string fixture=Path.GetFullPath("validation/analytics-gradle"),module=Path.Combine(fixture,"unityLibrary");Directory.CreateDirectory(Path.Combine(module,"src/main"));
  File.WriteAllText(Path.Combine(fixture,"settings.gradle"),"pluginManagement { repositories { google(); mavenCentral(); gradlePluginPortal() } }\ndependencyResolutionManagement { repositories { google(); mavenCentral() } }\nrootProject.name='ArrowAnalyticsVerification'\ninclude ':unityLibrary'\n");
  File.WriteAllText(Path.Combine(fixture,"build.gradle"),"plugins { id 'com.android.library' version '7.4.2' apply false }\n");
  File.WriteAllText(Path.Combine(fixture,"gradle.properties"),"org.gradle.jvmargs=-Xmx2048m\nandroid.useAndroidX=true\nandroid.suppressUnsupportedCompileSdk=36\n");
  File.WriteAllText(Path.Combine(fixture,"local.properties"),"sdk.dir="+Path.Combine(EditorApplication.applicationContentsPath,"PlaybackEngines/AndroidPlayer/SDK")+"\n");
  File.WriteAllText(Path.Combine(module,"build.gradle"),"apply plugin: 'com.android.library'\nandroid { namespace 'com.unity3d.player'; compileSdkVersion 36; buildToolsVersion '36.0.0'; defaultConfig { minSdkVersion 24 }; compileOptions { sourceCompatibility JavaVersion.VERSION_11; targetCompatibility JavaVersion.VERSION_11 } }\n");
  File.WriteAllText(Path.Combine(module,"src/main/AndroidManifest.xml"),"<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\"><application /></manifest>\n");
  AndroidAnalytics.Configure(module);AndroidAnalytics.Configure(module);
  string gradle=File.ReadAllText(Path.Combine(module,"build.gradle")),manifest=File.ReadAllText(Path.Combine(module,"src/main/AndroidManifest.xml"));
  check(gradle.Split(new[]{"apply from: 'arrow-analytics.gradle'"},StringSplitOptions.None).Length==2,"analytics export hook is idempotent for existing and future Android projects");
  check(File.ReadAllText(Path.Combine(fixture,"settings.gradle")).Split(new[]{"https://maven-android.solar-engine.com/repository/se_sdk_for_android/"},StringSplitOptions.None).Length==2,"analytics export adds the official Solar Maven repository once in settings dependency resolution");
  check(manifest.Contains("com.google.android.gms.permission.AD_ID")&&!manifest.Contains("READ_PHONE_STATE")&&!manifest.Contains("android:name=\"local.arrowlogic"),"analytics export adds network and advertising permissions without phone permissions or pre-consent Application initialization");
 }
}
