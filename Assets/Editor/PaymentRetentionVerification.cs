using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using ArrowReplica;

public static class PaymentRetentionVerification {
 static void Set(object target,string name,object value){target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(target,value);}
 public static void Run(Action<bool,string> check){
  var copy=PaymentRetentionCopy.Load();check(!string.IsNullOrWhiteSpace(copy.title)&&copy.primary=="Review Payment Options"&&copy.secondary=="Not now"&&copy.message.Contains("unchanged"),"payment retention copy encourages another try with an explicit dismiss choice and accurate unchanged balance message");
  var root=new GameObject("PaymentRetentionVerification");var app=root.AddComponent<GameApp>();app.Ui=new OriginalUi();app.Save=new SaveData{stage=7,gold=2000};app.Canvas=new GameObject("TestCanvas",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();app.Canvas.transform.SetParent(root.transform,false);
  var config=root.AddComponent<UserConfigService>();config.Begin(null,true);typeof(GameApp).GetProperty("UserConfig").SetValue(app,config);Set(app,"gameplayStarted",true);
  var page=new GameObject("CashWait",typeof(RectTransform),typeof(WithdrawWaitView));page.transform.SetParent(app.Canvas.transform,false);app.Modal=page;var wait=page.GetComponent<WithdrawWaitView>();Set(wait,"app",app);Set(wait,"cash",500);
  var status=new GameObject("Status",typeof(RectTransform),typeof(Text)).GetComponent<Text>();status.transform.SetParent(page.transform,false);Set(wait,"statusLabel",status);
  var events=new List<UiTrackEvent>();UiEventService.VerificationObserver=value=>events.Add(value);
  PaymentRetentionView popup=null;int reviews=0,closes=0;bool canReview=false;
  try{
   wait.HandlePayResult("cancel");check(!(bool)wait.GetType().GetField("retentionPending",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(wait)&&app.Save.gold==2000,"payment cancellation leaves balance unchanged without scheduling failure retention");
   wait.HandlePayPageOpened();wait.HandlePayResult("cancel");
   check((bool)wait.GetType().GetField("retentionPending",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(wait)&&app.Save.gold==2000,"cancellation returned from an opened checkout queues retention without changing balance");
   wait.CloseRetention();Set(wait,"failureHandled",false);
   wait.HandlePayResult("fail");check((bool)wait.GetType().GetField("retentionPending",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(wait)&&app.Modal==page&&app.Save.gold==2000,"explicit payment failure queues retention while preserving the payment page and balance");
   typeof(UserConfigData).GetProperty("WhetherRetain").SetValue(config.Data,false);wait.SendMessage("ShowPendingRetention");check(!wait.RetentionVisible&&!(bool)wait.GetType().GetField("retentionPending",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(wait),"remote whetherRetain false cancels pending failure reminder before display");
   typeof(UserConfigData).GetProperty("WhetherRetain").SetValue(config.Data,true);wait.HandlePayResult("failed");check(!(bool)wait.GetType().GetField("retentionPending",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(wait),"duplicate failure callbacks do not requeue a reminder for the same payment attempt");
   popup=PaymentRetentionView.Show(page.transform,app,500,()=>canReview,()=>reviews++,()=>closes++);Set(wait,"retention",popup);
   check(app.Modal==page&&popup.transform.parent==page.transform&&popup.GetComponent<Image>().raycastTarget,"retention is an input-blocking child overlay preserving native payment-result routing to CashWait");
   check(OriginalUi.Find(popup.transform,"Amount").GetComponent<Text>().text==CountryMoney.Coins(500)&&popup.GetComponentsInChildren<Button>().Length==3,"retention displays country-formatted requested withdrawal amount with review dismiss and close controls");
   check(events.Count==1&&events[0].PageCode=="PaymentRetentionPopup"&&events[0].FromSource=="CashWait","retention exposure is attributed to CashWait");
   check(!popup.Review()&&reviews==0,"unavailable review action cannot resume payment or create an order");
   canReview=true;OriginalUi.Find(popup.transform,"ReviewOptions").GetComponent<Button>().onClick.Invoke();popup=null;
   check(reviews==1&&closes==0&&app.Modal==page&&app.Save.gold==2000&&events.Count==2&&events[1].ButtonCode=="PaymentRetentionPopup_Review Payment Options","retention primary reviews options once without automatic order creation or balance changes");
   popup=PaymentRetentionView.Show(page.transform,app,500,()=>true,()=>reviews++,()=>closes++);Set(wait,"retention",popup);
   check(wait.CloseRetention()&&closes==1&&app.Modal==page,"system back can close retention while keeping the payment waiting page");popup=null;
   popup=PaymentRetentionView.Show(page.transform,app,500,()=>true,()=>reviews++,()=>closes++);Set(wait,"retention",popup);
   typeof(UserConfigData).GetProperty("WhetherRetain").SetValue(config.Data,false);wait.SendMessage("ShowPendingRetention");check(!wait.RetentionVisible&&closes==2,"a live configuration change closes an already visible retention popup");popup=null;
  }finally{UiEventService.VerificationObserver=null;Set(app,"gameplayStarted",false);UnityEngine.Object.DestroyImmediate(root);}
 }
}
