using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using ArrowReplica;

public static class WithdrawalGuideVerification {
 public static void Run(Action<bool,string> check){
  check(!WithdrawalGuideRules.Eligible(500,false,true,true)&&WithdrawalGuideRules.Eligible(500.01,false,true,true)&&!WithdrawalGuideRules.Eligible(499.99,false,true,true),"withdraw guide uses strict original balance greater than 500 rather than display currency or greater-or-equal");
  check(!WithdrawalGuideRules.Eligible(double.NaN,false,true,true)&&!WithdrawalGuideRules.Eligible(double.PositiveInfinity,false,true,true),"withdraw guide rejects invalid balances");
  check(!WithdrawalGuideRules.Eligible(650,true,true,true)&&!WithdrawalGuideRules.Eligible(650,false,false,true)&&!WithdrawalGuideRules.Eligible(650,false,true,false),"withdraw guide respects persisted display flag remote withdrawal switch and idle home scheduling");
  var old=JsonUtility.FromJson<SaveData>("{\"schema\":2,\"gold\":650}");check(!old.withdrawGuideShown,"old saves remain eligible without a guide flag migration");
  old.withdrawGuideShown=true;check(JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(old)).withdrawGuideShown,"guide display flag survives normal save serialization");
  var copy=WithdrawalGuideCopy.Load();check(copy.title=="Amazing progress!"&&copy.button=="Go to Withdraw"&&copy.later=="Keep playing"&&!string.IsNullOrEmpty(copy.note),"withdraw guide copy is editable in a bundled JSON file with a clear direct navigation action and dismiss choice");
  var go=new GameObject("WithdrawGuideVerification");var app=go.AddComponent<GameApp>();app.Ui=new OriginalUi();app.Save=new SaveData{stage=6,gold=650};app.Canvas=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();app.Canvas.transform.SetParent(go.transform,false);app.Main=app.Ui.Build("uiarrowescapegamepanel",app.Canvas.transform);
  var config=go.AddComponent<UserConfigService>();config.Begin(null,true);typeof(GameApp).GetProperty("UserConfig").SetValue(app,config);typeof(GameApp).GetField("gameplayStarted",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(app,true);
  var events=new List<UiTrackEvent>();UiEventService.VerificationObserver=value=>events.Add(value);
  int navigation=0;var popup=WithdrawalGuideView.Show(app,()=>navigation++);
  try{
   check(app.Modal==popup.gameObject&&popup.GetComponent<Image>().raycastTarget&&popup.GetComponentsInChildren<Button>(true).Length==3,"withdraw guide blocks underlying taps and offers withdraw keep-playing and close controls");
   check(OriginalUi.Find(popup.transform,"Balance").GetComponent<Text>().text==CountryMoney.Coins(650)&&OriginalUi.Find(popup.transform,"Milestone").GetComponent<Text>().text==string.Format(copy.milestone,CountryMoney.Coins(500)),"withdraw guide shows the same country-formatted balance and threshold as the HUD");
   check(events.Count==1&&events[0].PageCode=="WithdrawPopup"&&events[0].FromSource=="GameScene","withdraw guide records one exposure with its logical page code");
   config.Data.ShowBtnFlag=false;check(!popup.GoWithdraw()&&navigation==0,"withdraw guide cannot navigate through a disabled remote withdrawal switch");config.Data.ShowBtnFlag=true;
   OriginalUi.Find(popup.transform,"GoWithdraw").GetComponent<Button>().onClick.Invoke();
   check(navigation==1&&events.Count==2&&events[1].PageCode=="WithdrawPopup"&&events[1].ButtonCode=="WithdrawPopup_Go to Withdraw","withdraw CTA invokes navigation once and keeps correct click page and English label without making payment requests");
   check(!popup.GoWithdraw()&&navigation==1,"repeated guide navigation cannot open multiple withdrawal pages");
  }finally{UiEventService.VerificationObserver=null;typeof(GameApp).GetField("gameplayStarted",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(app,false);UnityEngine.Object.DestroyImmediate(go);}
 }
}
