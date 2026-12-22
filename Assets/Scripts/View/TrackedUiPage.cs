using System;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
 public sealed class TrackedUiPage:MonoBehaviour {
  public GameApp App{get;private set;}
  public string PageCode{get;private set;}
  public static void Show(GameObject root,GameApp app,string page,string from="",int? type=null){
   var marker=root.GetComponent<TrackedUiPage>()??root.AddComponent<TrackedUiPage>();marker.App=app;marker.PageCode=page;
   UiEventService.Page(app,page,from,type);
  }
  public static string FindPage(Transform target,string fallback="GameScene"){
   var marker=target?target.GetComponentInParent<TrackedUiPage>():null;return marker?marker.PageCode:fallback;
  }
 }
 public sealed class TrackedUiButton:MonoBehaviour {
  float lastAccepted=-10;
  public static void Bind(Button button,Func<bool> action,string englishLabel=null,bool track=true){
   var guard=button.GetComponent<TrackedUiButton>()??button.gameObject.AddComponent<TrackedUiButton>();
   button.onClick.RemoveAllListeners();
   button.onClick.AddListener(()=>{
    if(!button||!button.IsActive()||!button.IsInteractable())return;
    float now=Time.realtimeSinceStartup;if(now>=guard.lastAccepted&&now-guard.lastAccepted<1)return;guard.lastAccepted=now;
    var page=button.GetComponentInParent<TrackedUiPage>();
    UiTrackEvent captured=track&&page?UiEventService.CaptureClick(page.App,page.PageCode,englishLabel??button.name):null;
    // Capture page and state first; the action may destroy this button or navigate to another page.
    if(action())UiEventService.Submit(captured);
   });
  }
 }
}
