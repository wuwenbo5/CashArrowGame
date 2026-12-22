using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using ArrowReplica;

public static class NetworkLogVerification {
 public static void Run(Action<bool,string> check){
  string text=NetworkDebugLog.Sanitize("{\"code\":200,\"data\":{\"adjustToken\":\"test-token\",\"value\":5,\"nested\":[{\"api_key\":\"test-key\"}]}}");
  var data=JObject.Parse(text);check(data["data"]["adjustToken"].Value<string>()=="[REDACTED]"&&data["data"]["nested"][0]["api_key"].Value<string>()=="[REDACTED]"&&data["data"]["value"].Value<int>()==5,"debug HTTP logging redacts nested credentials while preserving useful JSON values");
  check(NetworkDebugLog.Sanitize("not json\nresponse")=="not json\nresponse"&&NetworkDebugLog.Sanitize("")=="","debug HTTP logging supports plain text HTML and empty response bodies");
  check(NetworkDebugLog.Url("https://example.test/api?q=hello&access_token=private&api-key=private")=="https://example.test/api?q=hello&access_token=[REDACTED]&api-key=[REDACTED]","debug HTTP logs redact query credentials without removing normal GET parameters");
  var logs=new List<string>();using(var request=UnityWebRequest.Get("http://127.0.0.1/never-sent"))using(var trace=new NetworkDebugLog.Exchange(request,true,logs.Add)){trace.Complete();}
  check(logs.Count==0,"a constructed but unsent request does not create misleading HTTP log pairs");
  string source=File.ReadAllText("Assets/Editor/Android/ApiBridge.java.txt"),rules=File.ReadAllText("Assets/Editor/Android/ApiBridge.pro");
  check(source.Contains("boolean isDebugPackage()")&&source.Contains("return BuildConfig.DEBUG;")&&rules.Contains("boolean isDebugPackage();"),"Android debug HTTP logs use the Gradle build variant with a preserved JNI entry");
  int sends=0;foreach(string file in Directory.GetFiles("Assets/Scripts","*.cs",SearchOption.AllDirectories)){
   string code=File.ReadAllText(file);if(code.Contains("SendWebRequest(")){sends++;check(file.Replace("\\","/").EndsWith("/NetworkDebugLog.cs"),"all project HTTP send sites use the central debug logging transport "+Path.GetFileName(file));}
  }
  check(sends==1,"project business requests have one centrally instrumented UnityWebRequest send location");
 }
 // Dedicated loopback integration: never sends a real device identifier, credential or business event.
 public static void VerifyLoopback(){
  var all=new List<string>();int cases=0;
  foreach(string scenario in new[]{"get","post","http-error","timeout","cancel","release"}){
   var logs=new List<string>();string path=scenario=="timeout"||scenario=="cancel"?"slow":scenario=="http-error"?"error":"ok";
   using(var request=new UnityWebRequest("http://127.0.0.1:18097/"+path+"?q=example&access_token=fake-secret",scenario=="post"?"POST":"GET")){
    request.downloadHandler=new DownloadHandlerBuffer();request.timeout=scenario=="timeout"?1:5;
    request.SetRequestHeader("Content-Type","application/json");request.SetRequestHeader("X-Api-Key","fake-key");request.SetRequestHeader("X-Session-Id","test-session");
    if(scenario=="post")request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes("{\"value\":42,\"adjustToken\":\"fake-token\"}"));
    using(var trace=new NetworkDebugLog.Exchange(request,scenario!="release",logs.Add)){
     var operation=trace.Send();if(scenario=="cancel")request.Abort();
     var clock=System.Diagnostics.Stopwatch.StartNew();while(!operation.isDone&&clock.Elapsed.TotalSeconds<8)Thread.Sleep(10);
     if(!operation.isDone)throw new Exception("Loopback request did not complete: "+scenario);
     trace.Complete();trace.Complete();
     if(scenario=="release"){if(logs.Count!=0)throw new Exception("Release emitted HTTP payload logs");}
     else{
      if(logs.Count!=2)throw new Exception("Expected exactly two logs for "+scenario+", got "+logs.Count);
      var req=JObject.Parse(logs[0].Substring(logs[0].IndexOf('{')));var res=JObject.Parse(logs[1].Substring(logs[1].IndexOf('{')));
      if(req["id"].Value<string>()!=res["id"].Value<string>()||!logs[0].StartsWith("[HTTP][Request]")||!logs[1].StartsWith("[HTTP][Response]"))throw new Exception("Broken HTTP log correlation");
      if(req["headers"]!=null||res["headers"]!=null||res["url"]!=null||res["method"]!=null||res["status"]!=null||res["elapsedMs"]!=null||res["response"]==null)throw new Exception("Unexpected metadata or headers in compact response logs");
      if(string.Join("",logs).Contains("fake-secret")||string.Join("",logs).Contains("fake-key")||string.Join("",logs).Contains("fake-token"))throw new Exception("Credentials leaked into HTTP logs");
      if((scenario=="get"||scenario=="post")&&request.responseCode!=200)throw new Exception("Loopback success not recorded");
      if(scenario=="http-error"&&request.responseCode!=503)throw new Exception("HTTP failure not recorded");
      if((scenario=="timeout"||scenario=="cancel")&&string.IsNullOrEmpty(res["error"]?.Value<string>()))throw new Exception("Terminal failure missing error");
     }
    }
   }
   all.Add(scenario+": PASS");all.AddRange(logs);cases++;
  }
  Directory.CreateDirectory("validation");File.WriteAllLines("validation/debug-http-loopback.txt",all);Debug.Log("DEBUG_HTTP_LOOPBACK_PASS "+cases);
 }
}
