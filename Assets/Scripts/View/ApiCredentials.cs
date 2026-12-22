using System;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ArrowReplica {
 [Serializable] sealed class TrackPayApiConfig {public string apiKeyBase64;}
 public static class ApiCredentials {
  static string trackPay,country;
  public static string TrackPay=>trackPay??(trackPay=Load("TrackPayApi"));
  public static string Country=>country??(country=Load("CountryApi"));
  static string Load(string resource){
   try{
    var asset=Resources.Load<TextAsset>("Recovery/Data/"+resource);
    var config=JsonUtility.FromJson<TrackPayApiConfig>(asset.text);
    string value=Encoding.UTF8.GetString(Convert.FromBase64String(config.apiKeyBase64));
    if(string.IsNullOrWhiteSpace(value)||value.IndexOfAny(new[]{'\r','\n'})>=0)throw new FormatException();
    return value;
   }catch(Exception){throw new InvalidOperationException("API header configuration is unavailable: "+resource);}
  }
  public static string ForUrl(string url){
   if(!Uri.TryCreate(url,UriKind.Absolute,out var uri))throw new ArgumentException("Invalid API request URL.");
   string path=uri.AbsolutePath.TrimEnd('/');
   if(path.EndsWith("/ip/getCity",StringComparison.Ordinal))return Country;
   foreach(string endpoint in new[]{"user/config/get","track/game-event","track/button-click","track/page-exposure","track/coin-change","game-order/goods","game-order/submit","user/suggestion/submit"})
    if(path.EndsWith("/"+endpoint,StringComparison.Ordinal))return TrackPay;
   throw new InvalidOperationException("No API header mapping exists for the requested endpoint.");
  }
  public static void Apply(UnityWebRequest request){request.SetRequestHeader("X-Api-Key",ForUrl(request.url));}
 }
}
