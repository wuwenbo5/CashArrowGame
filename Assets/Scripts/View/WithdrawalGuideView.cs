using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
 [Serializable] public sealed class WithdrawalGuideCopy {
  public string badge,title,milestone,balanceLabel,body,button,later,note;
  public static WithdrawalGuideCopy Load(){return JsonUtility.FromJson<WithdrawalGuideCopy>(Resources.Load<TextAsset>("Recovery/Data/WithdrawalGuide").text);}
 }
 public sealed class WithdrawalGuideController:MonoBehaviour {
  GameApp app;
  public void Initialize(GameApp owner){app=owner;}
  void LateUpdate(){
   if(!app||!app.GameplayStarted||app.Save==null)return;
   bool enabled=app.UserConfig&&app.UserConfig.WithdrawalEnabled;
   if(app.Modal&&app.Modal.GetComponent<WithdrawalGuideView>()){
    if(!enabled||app.UpdatePromptVisible)app.CloseModal();
    return;
   }
   bool idle=app.Main&&app.Main.activeInHierarchy&&!app.Modal&&!app.UpdatePromptVisible&&!app.AppPaused&&!app.Busy&&app.Board!=null&&!app.Board.Won&&!app.Board.Lost&&(!app.Effects||app.Effects.Idle)&&Screen.width<=Screen.height;
   if(!WithdrawalGuideRules.Eligible(app.Save.gold,app.Save.withdrawGuideShown,enabled,idle))return;
   WithdrawalGuideView.Show(app);
   app.Save.withdrawGuideShown=true;app.Persist();
  }
 }
 public sealed class WithdrawalGuideView:MonoBehaviour {
  GameApp app;
  RectTransform card,callToAction;
  float elapsed;
  bool handled;
  Action navigate;
  readonly List<Sprite> ownedSprites=new List<Sprite>();
  static readonly Color Gold=new Color(1,.78f,.26f);
  static readonly Color Ink=new Color(.20f,.14f,.43f);
  public static WithdrawalGuideView Show(GameApp app,Action navigate=null){
   var go=new GameObject("WithdrawPopup",typeof(RectTransform),typeof(Image),typeof(WithdrawalGuideView));
   go.transform.SetParent(app.Canvas.transform,false);var rt=(RectTransform)go.transform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
   go.GetComponent<Image>().color=new Color(.07f,.03f,.16f,.74f);
   var view=go.GetComponent<WithdrawalGuideView>();view.app=app;view.navigate=navigate??(()=>{WithdrawView.Show(app);});view.Build();app.Modal=go;go.transform.SetAsLastSibling();TrackedUiPage.Show(go,app,"WithdrawPopup","GameScene");return view;
  }
  Image Rounded(RectTransform target,Color color,int corner=28){
   // Tiny nine-sliced textures keep this one-off celebration light on memory and startup time.
   var source=WithdrawUi.SolidRoundRect(128,128,corner,color);
   var sprite=Sprite.Create(source.texture,source.rect,new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(corner,corner,corner,corner));
   ownedSprites.Add(sprite);
   var image=target.gameObject.AddComponent<Image>();image.sprite=sprite;image.type=Image.Type.Sliced;image.raycastTarget=false;return image;
  }
  void Build(){
   var ui=new WithdrawUi(app);var copy=WithdrawalGuideCopy.Load();var root=(RectTransform)transform;
   card=ui.Rect("CelebrationCard",root,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(900,1160),Vector2.zero);
   Rounded(card,WithdrawUi.C_PURPLE_LIGHT,32);
   var inner=ui.Rect("Face",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(882,1142),Vector2.zero);Rounded(inner,new Color(.985f,.97f,1),28);
   var badge=ui.Rect("MilestoneBadge",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(570,72),new Vector2(0,480));Rounded(badge,Gold,36);
   ui.Text(badge,"Badge",copy.badge,32,Ink,Vector2.zero,new Vector2(540,64),TextAnchor.MiddleCenter,true);
   var close=ui.Rect("Close",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(96,96),new Vector2(378,510));
   var closeImage=Rounded(close,new Color(.91f,.87f,.98f),48);closeImage.raycastTarget=true;
   ui.Text(close,"Label","X",34,Ink,Vector2.zero,new Vector2(80,80),TextAnchor.MiddleCenter,true);ui.Button(close,closeImage,()=>{return Dismiss();},"Close");

   var halo=ui.Rect("RewardHalo",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(260,260),new Vector2(0,325));
   var haloImage=halo.gameObject.AddComponent<Image>();haloImage.sprite=WithdrawUi.SolidRoundRect(128,128,64,new Color(1,.90f,.58f));haloImage.raycastTarget=false;
   var coin=ui.Rect("RewardIcon",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(180,180),new Vector2(0,325));
   var money=app.Main?OriginalUi.Find(app.Main.transform,"m_imgMoneyIcon"):null;var existing=money?money.GetComponent<Image>():null;
   if(existing&&existing.sprite){var icon=coin.gameObject.AddComponent<Image>();icon.sprite=existing.sprite;icon.preserveAspect=true;icon.raycastTarget=false;}
   else ui.Text(coin,"Currency",CountryService.Current.CurrencyUnit,80,WithdrawUi.C_GREEN,Vector2.zero,new Vector2(170,160),TextAnchor.MiddleCenter,true);
   foreach(var pos in new[]{new Vector2(-210,370),new Vector2(205,300),new Vector2(-170,245),new Vector2(170,405)}){
    var sparkle=ui.Rect("Sparkle",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(32,32),pos);ui.Flat(sparkle,"Vertical",new Vector2(7,32),Vector2.zero,Gold);ui.Flat(sparkle,"Horizontal",new Vector2(32,7),Vector2.zero,Gold);sparkle.localRotation=Quaternion.Euler(0,0,15);
   }
   ui.Text(card,"Title",copy.title,64,Ink,new Vector2(0,165),new Vector2(790,100),TextAnchor.MiddleCenter,true);
   ui.Text(card,"Milestone",string.Format(copy.milestone,CountryMoney.Coins(WithdrawalGuideRules.Threshold)),38,WithdrawUi.C_PURPLE,new Vector2(0,92),new Vector2(800,70),TextAnchor.MiddleCenter,true);
   var balance=ui.Rect("BalanceHighlight",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(780,200),new Vector2(0,-70));Rounded(balance,new Color(.93f,.90f,.99f),28);
   ui.Text(balance,"BalanceLabel",copy.balanceLabel,28,WithdrawUi.C_PURPLE,new Vector2(0,62),new Vector2(720,50),TextAnchor.MiddleCenter,true);
   var amount=ui.Text(balance,"Balance",CountryMoney.Coins(app.Save.gold),96,WithdrawUi.C_GREEN,new Vector2(0,-20),new Vector2(740,125),TextAnchor.MiddleCenter,true);amount.resizeTextForBestFit=true;amount.resizeTextMinSize=46;amount.resizeTextMaxSize=96;
   ui.Text(card,"Body",copy.body,36,Ink,new Vector2(0,-237),new Vector2(780,120),TextAnchor.MiddleCenter,false);
   callToAction=ui.Rect("GoWithdraw",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(760,138),new Vector2(0,-370));
   var button=ui.SlicedImage(callToAction,WithdrawUi.SP_SUBMIT,new Vector4(60,45,60,45),Color.white);ui.Text(callToAction,"Label",copy.button,52,Color.white,Vector2.zero,new Vector2(720,115),TextAnchor.MiddleCenter,true);ui.Button(callToAction,button,()=>{return GoWithdraw();},"Go to Withdraw");
   var later=ui.Rect("KeepPlaying",card,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(690,84),new Vector2(0,-487));var hit=later.gameObject.AddComponent<Image>();hit.color=Color.clear;
   ui.Text(later,"Label",copy.later,35,WithdrawUi.C_PURPLE,Vector2.zero,new Vector2(660,76),TextAnchor.MiddleCenter,false);ui.Button(later,hit,()=>{return Dismiss();},"Keep playing");
   ui.Text(card,"RequirementsNote",copy.note,25,WithdrawUi.C_PH,new Vector2(0,-549),new Vector2(800,44),TextAnchor.MiddleCenter,false);
   card.localScale=Vector3.one*(Application.isPlaying ? .88f : 1);
  }
  public bool GoWithdraw(){
   if(handled||!app||app.Modal!=gameObject||app.UpdatePromptVisible||!app.UserConfig||!app.UserConfig.WithdrawalEnabled)return false;
   handled=true;navigate();return true;
  }
  public bool Dismiss(){if(handled||!app||app.Modal!=gameObject)return false;handled=true;app.CloseModal();return true;}
  void OnDestroy(){foreach(var sprite in ownedSprites)if(sprite){if(Application.isPlaying)Destroy(sprite);else DestroyImmediate(sprite);}}
  void Update(){
   elapsed+=Time.unscaledDeltaTime;
   if(card){float t=Mathf.Clamp01(elapsed/.28f);float back=1+2.1f*Mathf.Pow(t-1,3)+1.1f*Mathf.Pow(t-1,2);card.localScale=Vector3.one*Mathf.LerpUnclamped(.88f,1,back);}
   if(callToAction)callToAction.localScale=Vector3.one*(1+.014f*Mathf.Sin(elapsed*Mathf.PI*1.4f));
  }
 }
}
