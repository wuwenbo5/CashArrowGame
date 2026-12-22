using System;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
 public static class AppStoreNavigator {
  public static void Open(){
   string package=Application.identifier;
#if UNITY_ANDROID && !UNITY_EDITOR
   try{
    using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=player.GetStatic<AndroidJavaObject>("currentActivity")){
     package=activity.Call<string>("getPackageName");
     using(var uriClass=new AndroidJavaClass("android.net.Uri"))using(var uri=uriClass.CallStatic<AndroidJavaObject>("parse","market://details?id="+Uri.EscapeDataString(package)))using(var intent=new AndroidJavaObject("android.content.Intent","android.intent.action.VIEW",uri)){
      using(var ignored=intent.Call<AndroidJavaObject>("setPackage","com.android.vending")){activity.Call("startActivity",intent);}return;
     }
    }
   }catch(AndroidJavaException){ }
#endif
   Application.OpenURL("https://play.google.com/store/apps/details?id="+Uri.EscapeDataString(package));
  }
 }
 public sealed class UpdatePromptView:MonoBehaviour {
  public bool IsForced{get;private set;}
  public bool LaterVisible=>later&&later.activeSelf;
  GameObject later;
  Text body;
  Action dismiss,openStore;
  bool disposed;
  float lastStoreOpen=-10;
  public static UpdatePromptView Show(GameApp app,string version,bool force,Action dismissed,Action store=null){
   var go=new GameObject("UpdatePrompt",typeof(RectTransform),typeof(Image),typeof(UpdatePromptView));go.transform.SetParent(app.Canvas.transform,false);
   var rt=(RectTransform)go.transform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;go.GetComponent<Image>().color=new Color(0,0,0,.65f);
   var view=go.GetComponent<UpdatePromptView>();view.IsForced=force;view.dismiss=dismissed;view.openStore=store??new Action(AppStoreNavigator.Open);
   var ui=new WithdrawUi(app);var card=ui.Rect("Card",rt,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(860,760),Vector2.zero);ui.SlicedImage(card,WithdrawUi.SP_PANEL,new Vector4(60,60,60,60),WithdrawUi.C_WHITE);
   ui.Text(card,"Title","New version available",58,WithdrawUi.C_PURPLE,new Vector2(0,245),new Vector2(760,120),TextAnchor.MiddleCenter,true);
   ui.Text(card,"Version","Version "+version,34,WithdrawUi.C_PURPLE,new Vector2(0,140),new Vector2(730,70),TextAnchor.MiddleCenter,false);
   view.body=ui.Text(card,"Body",force?"Please update to continue playing.":"Update now for the latest version.",40,WithdrawUi.C_PURPLE,new Vector2(0,25),new Vector2(730,150),TextAnchor.MiddleCenter,false);
   var update=ui.Rect("Update",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(680,120),new Vector2(0,-155));var button=ui.SlicedImage(update,WithdrawUi.SP_SUBMIT,new Vector4(60,45,60,45),Color.white);ui.Text(update,"Label","Update & Play",44,Color.white,Vector2.zero,new Vector2(650,100),TextAnchor.MiddleCenter,true);ui.Button(update,button,()=>{return view.OpenStore();},"UpdatePrompt_Update & Play");
   var later=ui.Rect("Later",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(680,90),new Vector2(0,-290));var hit=later.gameObject.AddComponent<Image>();hit.color=Color.clear;ui.Text(later,"Label","Later",36,WithdrawUi.C_PURPLE,Vector2.zero,new Vector2(650,80),TextAnchor.MiddleCenter,false);ui.Button(later,hit,()=>{return view.TryClose();},"UpdatePrompt_Later");view.later=later.gameObject;view.later.SetActive(!force);
   go.transform.SetAsLastSibling();TrackedUiPage.Show(go,app,"UpdatePrompt");return view;
  }
  public void RequireUpdate(){IsForced=true;if(later)later.SetActive(false);if(body)body.text="Please update to continue playing.";}
  public bool TryClose(){if(IsForced||disposed)return false;disposed=true;gameObject.SetActive(false);NotifyDismissed();if(Application.isPlaying)Destroy(gameObject);else DestroyImmediate(gameObject);return true;}
  public bool OpenStore(){if(disposed||Time.realtimeSinceStartup-lastStoreOpen<1)return false;lastStoreOpen=Time.realtimeSinceStartup;openStore();if(!IsForced)TryClose();return true;}
  void NotifyDismissed(){var callback=dismiss;dismiss=null;callback?.Invoke();}
  void LateUpdate(){if(!disposed)transform.SetAsLastSibling();}
  void OnDestroy(){NotifyDismissed();}
 }
}
