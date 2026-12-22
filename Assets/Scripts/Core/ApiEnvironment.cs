using System;
using UnityEngine;

namespace ArrowReplica {
 public static class ApiEnvironment {
  public const string TestBaseUrl="https://tete.arrowsweep.win/api/";
  const string AndroidBridge="local.arrowlogic.replica.ApiBridge";
  static string cachedBaseUrl;
  public static string BaseUrl {
   get {
    if(cachedBaseUrl==null){
#if UNITY_ANDROID && !UNITY_EDITOR
     cachedBaseUrl=Resolve(true,ReadAndroidBaseUrl,message=>Debug.LogError(message));
#else
     cachedBaseUrl=Resolve(false,null,null);
#endif
    }
    return cachedBaseUrl;
   }
  }
  public static string Url(string relativePath){return string.IsNullOrEmpty(BaseUrl)?"":BaseUrl+relativePath.TrimStart('/');}
  // Kept platform independent so the Android missing-bridge branch can be verified without a device.
  public static string Resolve(bool android,Func<string> nativeRead,Action<string> reportError){
   if(!android)return TestBaseUrl;
   try {
    string url=NormalizeBaseUrl(nativeRead==null?null:nativeRead());
    if(url.Length>0)return url;
   }catch(Exception){ }
   reportError?.Invoke("[ApiEnvironment] Android API_BASE_URL is unavailable. Rebuild the native app with the API environment Gradle configuration.");
   return "";
  }
  public static bool IsHttpUrl(string value){return Uri.TryCreate(value,UriKind.Absolute,out var uri)&&!string.IsNullOrEmpty(uri.Host)&&(uri.Scheme==Uri.UriSchemeHttps||uri.Scheme==Uri.UriSchemeHttp);}
  public static string NormalizeBaseUrl(string value){
   if(string.IsNullOrWhiteSpace(value))return "";
   value=value.Trim();if(!IsHttpUrl(value))return "";
   var uri=new Uri(value);if(uri.Query.Length>0||uri.Fragment.Length>0)return "";
   return value.TrimEnd('/')+"/";
  }
#if UNITY_ANDROID && !UNITY_EDITOR
  static string ReadAndroidBaseUrl(){using(var bridge=new AndroidJavaClass(AndroidBridge))return bridge.CallStatic<string>("getApiBaseUrl");}
#endif
 }
}
