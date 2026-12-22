using UnityEngine;
namespace ArrowReplica {
 public static class CollisionHaptics {
  public const long DurationMs=150;
  public static int Requests{get;private set;}
  public static void Play(bool enabled){
   if(!enabled)return;Requests++;
#if UNITY_ANDROID && !UNITY_EDITOR
   try{
    using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
    using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity"))
    using(var vibrator=activity.Call<AndroidJavaObject>("getSystemService","vibrator")){
     if(vibrator==null||!vibrator.Call<bool>("hasVibrator"))return;
     using(var version=new AndroidJavaClass("android.os.Build$VERSION")){
      if(version.GetStatic<int>("SDK_INT")>=26){using(var effectClass=new AndroidJavaClass("android.os.VibrationEffect"))using(var effect=effectClass.CallStatic<AndroidJavaObject>("createOneShot",DurationMs,-1))vibrator.Call("vibrate",effect);}
      else vibrator.Call("vibrate",DurationMs);
     }
    }
   }catch(AndroidJavaException e){Debug.LogWarning("Collision vibration unavailable: "+e.Message);}
#endif
  }
 }
}
