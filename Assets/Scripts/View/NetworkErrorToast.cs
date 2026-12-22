using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
 public sealed class NetworkErrorToast:MonoBehaviour {
  float elapsed;
  public static NetworkErrorToast Show(GameObject owner,GameApp app,ApiRequestError error){
   if(!owner||!app)return null;
   foreach(var existing in owner.GetComponentsInChildren<NetworkErrorToast>(true)){
    existing.gameObject.SetActive(false);if(Application.isPlaying)Destroy(existing.gameObject);else DestroyImmediate(existing.gameObject);
   }
   var ui=new WithdrawUi(app);var rt=ui.Rect("NetworkErrorToast",owner.transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(840,220),new Vector2(0,-550));
   var image=ui.SlicedImage(rt,WithdrawUi.SP_PANEL,new Vector4(60,60,60,60),Color.white);image.raycastTarget=false;
   var label=ui.Text(rt,"Message",error?.UserMessage??ApiRequestError.GenericMessage,34,WithdrawUi.C_PURPLE,Vector2.zero,new Vector2(760,180),TextAnchor.MiddleCenter,false);
   label.supportRichText=false;label.resizeTextForBestFit=true;label.resizeTextMinSize=24;label.resizeTextMaxSize=34;
   var group=rt.gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
   rt.SetAsLastSibling();return rt.gameObject.AddComponent<NetworkErrorToast>();
  }
  void Update(){elapsed+=Time.unscaledDeltaTime;if(elapsed>=3.5f)Destroy(gameObject);}
 }
}
