using System;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ArrowReplica {
 public static class NativeAnalytics {
  public static bool IsAndroid {
   get {
#if UNITY_ANDROID && !UNITY_EDITOR
    return true;
#else
    return false;
#endif
   }
  }
  public static void Begin(){
#if UNITY_ANDROID && !UNITY_EDITOR
   try{using(var bridge=new AndroidJavaClass("local.arrowlogic.replica.AnalyticsBridge"))using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))bridge.CallStatic("begin",activity);}
   catch(AndroidJavaException){Debug.LogWarning("[Analytics] Native SDK bridge unavailable.");}
#endif
  }
  public static bool InitializeAdjust(string token){
#if UNITY_ANDROID && !UNITY_EDITOR
   try{using(var bridge=new AndroidJavaClass("local.arrowlogic.replica.AnalyticsBridge"))using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))return bridge.CallStatic<bool>("initializeAdjust",activity,token);}
   catch(AndroidJavaException){return false;}
#else
   return true;
#endif
  }
  public static string AndroidId(){
#if UNITY_ANDROID && !UNITY_EDITOR
   try{using(var bridge=new AndroidJavaClass("local.arrowlogic.replica.AnalyticsBridge"))using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))return bridge.CallStatic<string>("getAndroidId",activity)??"";}
   catch(AndroidJavaException){return "";}
#else
   return "";
#endif
  }
  public static JObject Snapshot(){
#if UNITY_ANDROID && !UNITY_EDITOR
   try{using(var bridge=new AndroidJavaClass("local.arrowlogic.replica.AnalyticsBridge"))using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))return HomeExposureRules.Snapshot(bridge.CallStatic<string>("snapshot",activity));}
   catch(AndroidJavaException){return new JObject();}
#else
   return new JObject{{"androidId",WithdrawApi.DeviceId()},{"settled",true},{"gaidSettled",true},{"extra",new JObject()}};
#endif
  }
 }
}
