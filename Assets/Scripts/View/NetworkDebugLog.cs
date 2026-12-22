using System;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace ArrowReplica {
 public static class NetworkDebugLog {
  static bool? enabled;
  static long sequence;
  public static bool Enabled {
   get {
    if(enabled.HasValue)return enabled.Value;
#if UNITY_ANDROID && !UNITY_EDITOR
    try{using(var bridge=new AndroidJavaClass("local.arrowlogic.replica.ApiBridge"))enabled=bridge.CallStatic<bool>("isDebugPackage");}catch(Exception){enabled=false;}
#else
    enabled=UnityEngine.Debug.isDebugBuild;
#endif
    return enabled.Value;
   }
  }
  public static Exchange Begin(UnityWebRequest request){return new Exchange(request,Enabled,message=>UnityEngine.Debug.LogFormat(LogType.Log,LogOption.NoStacktrace,null,"{0}",message));}
  public sealed class Exchange:IDisposable {
   readonly UnityWebRequest request;
   readonly bool logging;
   readonly Action<string> output;
   readonly string id;
   bool started,finished;
   public Exchange(UnityWebRequest request,bool logging,Action<string> output){this.request=request;this.logging=logging;this.output=output;id=Interlocked.Increment(ref sequence).ToString();}
   public UnityWebRequestAsyncOperation Send(){
    if(started)throw new InvalidOperationException("A logged request can only be sent once.");
    started=true;
    if(logging)try{
     Write("Request",new JObject{{"id",id},{"method",request.method},{"url",Url(request.url)},{"body",Body(request.uploadHandler?.data)},{"timeoutSeconds",request.timeout}});
    }catch(Exception){Write("Request",new JObject{{"id",id},{"error","Request detail unavailable."}});}
    try{var operation=request.SendWebRequest();operation.completed+=_=>Complete();return operation;}
    catch(Exception error){Complete("Request start failed: "+error.GetType().Name);throw;}
   }
   public void Complete(string reason=null){
    if(!started||finished)return;finished=true;if(!logging)return;
    try{
     var response=new JObject{{"id",id},{"response",Sanitize(request.downloadHandler?.text??"")}};
     string error=reason??request.error;if(!string.IsNullOrEmpty(error))response["error"]=error;
     Write("Response",response);
    }catch(Exception){Write("Response",new JObject{{"id",id},{"error",reason??"Response unavailable or request disposed."}});}
   }
   public void Dispose(){if(!started||finished)return;try{Complete(!request.isDone?"Request cancelled before completion.":null);}catch(Exception){Complete("Request disposed before completion.");}}
   void Write(string phase,JObject value){try{output?.Invoke("[HTTP]["+phase+"] "+value.ToString(Formatting.None));}catch(Exception){}}
  }
  static string Body(byte[] bytes)=>bytes==null?"":Sanitize(Encoding.UTF8.GetString(bytes));
  static bool Secret(string name){name=(name??"").Replace("-","").Replace("_","").ToLowerInvariant();return name.Contains("token")||name.Contains("apikey")||name.Contains("authorization")||name.Contains("password")||name.Contains("secret")||name.Contains("cookie");}
  public static string Sanitize(string text){
   if(string.IsNullOrEmpty(text))return text??"";
   try{var json=JToken.Parse(text);Clean(json);return json.ToString(Formatting.None);}catch(JsonException){return text;}
  }
  static void Clean(JToken token){if(token is JObject obj){foreach(var prop in obj.Properties()){if(Secret(prop.Name))prop.Value="[REDACTED]";else Clean(prop.Value);}}else if(token is JArray array)foreach(var child in array)Clean(child);}
  public static string Url(string url){
   if(string.IsNullOrEmpty(url))return url??"";int query=url.IndexOf('?');if(query<0)return url;
   int hash=url.IndexOf('#',query);string suffix=hash<0?"":url.Substring(hash);string value=hash<0?url.Substring(query+1):url.Substring(query+1,hash-query-1);
   var parts=value.Split('&');for(int i=0;i<parts.Length;i++){int eq=parts[i].IndexOf('=');string name=eq<0?parts[i]:parts[i].Substring(0,eq);if(Secret(Uri.UnescapeDataString(name)))parts[i]=name+"=[REDACTED]";}
   return url.Substring(0,query+1)+string.Join("&",parts)+suffix;
  }
 }
}
