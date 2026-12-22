using System;
using System.Reflection;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;
using ArrowReplica;

public static class ApiErrorVerification {
 static string Body(object code,object message){return new JObject{{"code",JToken.FromObject(code)},{"message",JToken.FromObject(message)}}.ToString();}
 public static void Run(Action<bool,string> check){
  string endpoint="game-order/submit",generic=ApiRequestError.GenericMessage;
  var expected=ApiRequestError.FromResponse(endpoint,200,Body(4011,"  Please select a different payment method.  "));
  check(expected.UserMessage=="Please select a different payment method."&&expected.BusinessCode==4011&&expected.HttpStatus==200,"order business 4011 displays the nonempty server message from a valid HTTP200 response");
  foreach(int code in new[]{200,400,401,403,404,500,4010,4012})check(ApiRequestError.FromResponse(endpoint,200,Body(code,"Internal service details")).UserMessage==generic,"unapproved business code uses generic network message "+code);
  foreach(int status in new[]{0,400,401,403,404,500,503})check(ApiRequestError.FromResponse(endpoint,status,Body(4011,"Raw proxy response")).UserMessage==generic,"HTTP status cannot authorize server text even with body code 4011 "+status);
  foreach(string body in new[]{"", "broken", "<html>upstream failure</html>", "[]", "{\"code\":\"4011\",\"message\":\"untyped\"}","{\"message\":\"missing code\"}","{\"code\":4011}","{\"code\":4011,\"message\":null}","{\"code\":4011,\"message\":123}",Body(4011," \n\t "),Body(4011,new string('x',501)),Body(4011,"bad\u0001text")})
   check(ApiRequestError.FromResponse(endpoint,200,body).UserMessage==generic,"empty malformed or invalid business error message falls back to generic text");
  check(ApiRequestError.FromResponse(endpoint,200,Body(4011,"should not show"),"timeout").UserMessage==generic,"timeout and transport error override apparent business error text");
  foreach(string other in new[]{"game-order/goods","user/suggestion/submit","user/config/get","ip/getCity","track/game-event","track/button-click","track/page-exposure"})check(ApiRequestError.FromResponse(other,200,Body(4011,"endpoint mismatch")).UserMessage==generic,"4011 is whitelisted only for the order-submit endpoint "+other);
  var appRoot=new GameObject("ApiErrorUiVerification");var app=appRoot.AddComponent<GameApp>();app.Ui=new OriginalUi();app.Save=new SaveData();app.Canvas=new GameObject("TestCanvas",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();app.Canvas.transform.SetParent(appRoot.transform,false);
  var page=new GameObject("ExistingPaymentPage",typeof(RectTransform),typeof(WithdrawWaitView));page.transform.SetParent(app.Canvas.transform,false);app.Modal=page;
  var label=new GameObject("Status",typeof(RectTransform),typeof(Text)).GetComponent<Text>();label.transform.SetParent(page.transform,false);
  var wait=page.GetComponent<WithdrawWaitView>();var flags=BindingFlags.Instance|BindingFlags.NonPublic;
  typeof(WithdrawWaitView).GetField("app",flags).SetValue(wait,app);typeof(WithdrawWaitView).GetField("statusLabel",flags).SetValue(wait,label);
  try{
   typeof(WithdrawWaitView).GetField("submitting",flags).SetValue(wait,true);
   var rich=ApiRequestError.FromResponse(endpoint,200,Body(4011,"<b>Server text</b>"));
   typeof(WithdrawWaitView).GetMethod("OnOrderFail",flags).Invoke(wait,new object[]{rich});
   var toast=page.GetComponentInChildren<NetworkErrorToast>();var text=toast.GetComponentInChildren<Text>();
   check(app.Modal==page&&page.activeSelf&&text.text=="<b>Server text</b>"&&!text.supportRichText&&!label.supportRichText,"allowed server text renders as plain text in a toast without closing the payment page");
   check(!(bool)typeof(WithdrawWaitView).GetField("submitting",flags).GetValue(wait),"an order failure releases the submitting state so the user can retry");
   typeof(WithdrawWaitView).GetMethod("OnOrderFail",flags).Invoke(wait,new object[]{ApiRequestError.FromResponse(endpoint,503,Body(4011,"private details"))});
   toast=page.GetComponentInChildren<NetworkErrorToast>();check(page.GetComponentsInChildren<NetworkErrorToast>().Length==1&&toast.GetComponentInChildren<Text>().text==generic&&label.text==generic,"repeated failures replace the active toast and unapproved HTTP errors show only the generic message");
   typeof(WithdrawWaitView).GetMethod("OnGoodsFail",flags).Invoke(wait,new object[]{expected});
   check(label.text==generic&&app.Modal==page,"goods errors cannot accidentally display order-only server text");
  }finally{UnityEngine.Object.DestroyImmediate(appRoot);}
 }
}
