using System;
using System.IO;
using UnityEngine.Networking;
using ArrowReplica;

public static class ApiCredentialsVerification {
 public static void Run(Action<bool,string> check){
  check(!string.IsNullOrWhiteSpace(ApiCredentials.Country)&&!string.IsNullOrWhiteSpace(ApiCredentials.TrackPay)&&ApiCredentials.Country!=ApiCredentials.TrackPay,"country and track-pay use the two distinct ArrowTrek credential groups");
  foreach(string endpoint in new[]{"ip/getCity","user/config/get","track/game-event","track/button-click","track/page-exposure","track/coin-change","game-order/goods","game-order/submit","user/suggestion/submit"}){
   foreach(string host in new[]{"https://tete.arrowsweep.win/api/","https://apap.arrowsweep.win/api/"}){
    using(var request=UnityWebRequest.Get(host+endpoint+"?example=1")){
     ApiCredentials.Apply(request);
     check(request.GetRequestHeader("X-Api-Key")== (endpoint=="ip/getCity"?ApiCredentials.Country:ApiCredentials.TrackPay),"reference API header mapping "+endpoint+" "+new Uri(host).Host);
    }
   }
  }
  bool rejected=false;try{ApiCredentials.ForUrl("https://example.test/unknown");}catch(InvalidOperationException){rejected=true;}
  check(rejected,"unmapped API requests cannot silently choose a different credential");
  check(WithdrawApi.API_KEY==ApiCredentials.TrackPay,"withdraw API compatibility property shares the central credential");
  foreach(string name in new[]{"CountryService","UserConfigService","HomeExposureService","UiEventService","WithdrawApi","SupportView"}){
   string source=File.ReadAllText("Assets/Scripts/View/"+name+".cs");
   check(source.Contains("ApiCredentials.Apply(")&&!source.Contains("SetRequestHeader(\"X-Api-Key\""),name+" uses the central X-Api-Key header mapping");
  }
 }
}
