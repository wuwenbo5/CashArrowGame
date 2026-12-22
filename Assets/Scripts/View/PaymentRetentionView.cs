using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
 [Serializable] public sealed class PaymentRetentionCopy {
  public string badge,title,amountLabel,message,encouragement,guidance,primary,secondary,note;
  public static PaymentRetentionCopy Load(){return JsonUtility.FromJson<PaymentRetentionCopy>(Resources.Load<TextAsset>("Recovery/Data/PaymentRetention").text);}
 }
 /// <summary>Child overlay: CashWait stays alive, preserving payment selection and result routing.</summary>
 public sealed class PaymentRetentionView:MonoBehaviour {
  GameApp app;
  Func<bool> canReview;
  Action review,dismiss;
  RectTransform card,buttonFace;
  float elapsed;
  bool handled;
  readonly List<Sprite> sprites=new List<Sprite>();
  public static PaymentRetentionView Show(Transform parent,GameApp app,int cash,Func<bool> canReview,Action review,Action dismiss){
   var go=new GameObject("PaymentRetentionPopup",typeof(RectTransform),typeof(Image),typeof(PaymentRetentionView));go.transform.SetParent(parent,false);
   var rt=(RectTransform)go.transform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
   go.GetComponent<Image>().color=new Color(.07f,.03f,.16f,.74f);
   var view=go.GetComponent<PaymentRetentionView>();view.app=app;view.canReview=canReview;view.review=review;view.dismiss=dismiss;view.Build(cash);
   go.transform.SetAsLastSibling();TrackedUiPage.Show(go,app,"PaymentRetentionPopup","CashWait");return view;
  }
  Image Round(RectTransform target,Color color,int radius=28){
   var source=WithdrawUi.SolidRoundRect(128,128,radius,color);var sprite=Sprite.Create(source.texture,source.rect,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(radius,radius,radius,radius));sprites.Add(sprite);
   var image=target.gameObject.AddComponent<Image>();image.sprite=sprite;image.type=Image.Type.Sliced;image.raycastTarget=false;return image;
  }
  void Build(int cash){
   var ui=new WithdrawUi(app);var copy=PaymentRetentionCopy.Load();var gold=new Color(1,.80f,.31f);var ink=WithdrawUi.C_PURPLE;
   card=ui.Rect("Card",transform,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(900,1170),Vector2.zero);Round(card,WithdrawUi.C_PURPLE_LIGHT,32);
   var face=ui.Rect("Face",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(884,1154),Vector2.zero);Round(face,WithdrawUi.C_PANEL,28);
   var badge=ui.Rect("Badge",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(620,68),new Vector2(0,485));Round(badge,gold,34);
   ui.Text(badge,"Label",copy.badge,28,ink,Vector2.zero,new Vector2(580,60),TextAnchor.MiddleCenter,true);
   var title=ui.Text(card,"Title",copy.title,58,ink,new Vector2(0,372),new Vector2(760,140),TextAnchor.MiddleCenter,true);title.resizeTextForBestFit=true;title.resizeTextMinSize=42;title.resizeTextMaxSize=58;
   var amountCard=ui.Rect("AmountCard",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(780,190),new Vector2(0,172));Round(amountCard,new Color(.93f,.90f,.99f),28);
   ui.Text(amountCard,"AmountLabel",copy.amountLabel,29,ink,new Vector2(0,57),new Vector2(730,50),TextAnchor.MiddleCenter,true);
   var amount=ui.Text(amountCard,"Amount",CountryMoney.Coins(cash),88,WithdrawUi.C_GREEN,new Vector2(0,-25),new Vector2(730,115),TextAnchor.MiddleCenter,true);amount.resizeTextForBestFit=true;amount.resizeTextMinSize=44;amount.resizeTextMaxSize=88;
   ui.Text(card,"Message",copy.message,37,ink,new Vector2(0,-10),new Vector2(780,128),TextAnchor.MiddleCenter,false);
   ui.Text(card,"Encouragement",copy.encouragement,38,WithdrawUi.C_GREEN,new Vector2(0,-139),new Vector2(770,110),TextAnchor.MiddleCenter,true);
   ui.Text(card,"Guidance",copy.guidance,33,ink,new Vector2(0,-254),new Vector2(765,116),TextAnchor.MiddleCenter,false);
   var primary=ui.Rect("ReviewOptions",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(780,138),new Vector2(0,-377));
   var image=ui.SlicedImage(primary,WithdrawUi.SP_SUBMIT,new Vector4(60,45,60,45),Color.white);buttonFace=primary;
   ui.Text(primary,"Label",copy.primary,44,Color.white,Vector2.zero,new Vector2(735,116),TextAnchor.MiddleCenter,true);ui.Button(primary,image,()=>{return Review();},"Review Payment Options");
   var later=ui.Rect("NotNow",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(690,80),new Vector2(0,-490));var hit=later.gameObject.AddComponent<Image>();hit.color=Color.clear;
   ui.Text(later,"Label",copy.secondary,34,ink,Vector2.zero,new Vector2(660,72),TextAnchor.MiddleCenter,false);ui.Button(later,hit,()=>{return Close();},"Not now");
   var close=ui.Rect("Close",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(88,88),new Vector2(379,514));var closeHit=Round(close,new Color(.91f,.87f,.98f),44);closeHit.raycastTarget=true;
   ui.Text(close,"Label","X",32,ink,Vector2.zero,new Vector2(80,80),TextAnchor.MiddleCenter,true);ui.Button(close,closeHit,()=>{return Close();},"Close payment reminder");
   ui.Text(card,"Note",copy.note,24,WithdrawUi.C_PH,new Vector2(0,-550),new Vector2(800,44),TextAnchor.MiddleCenter,false);
  }
  public bool Review(){if(handled||app.UpdatePromptVisible||!(canReview?.Invoke()??false))return false;handled=true;gameObject.SetActive(false);review?.Invoke();Release();return true;}
  public bool Close(){if(handled)return false;handled=true;gameObject.SetActive(false);dismiss?.Invoke();Release();return true;}
  void Release(){if(Application.isPlaying)Destroy(gameObject);else DestroyImmediate(gameObject);}
  void Update(){elapsed+=Time.unscaledDeltaTime;if(card)card.localScale=Vector3.one*Mathf.Lerp(.90f,1,1-Mathf.Pow(1-Mathf.Clamp01(elapsed/.24f),3));if(buttonFace)buttonFace.localScale=Vector3.one*(1+.012f*Mathf.Sin(elapsed*Mathf.PI*1.2f));}
  void OnDestroy(){foreach(var sprite in sprites)if(sprite){if(Application.isPlaying)Destroy(sprite);else DestroyImmediate(sprite);}}
 }
}
