using System;
using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ArrowReplica {
 [Serializable] public class CityConfigCache {
  public int schema=1;
  public string sig,appCountry,countryCode,appLanguage;
  public double multiplierUsd,displayMultiplier;
  public long ts;
 }
 [Serializable] public class CountryMarket {public string country,unit;public double grade;}
 [Serializable] public class CountryMarketTable {public CountryMarket[] markets;}
 public static class CountryMarkets {
  static CountryMarketTable table;
  static CountryMarket Find(string country){if(table==null)table=JsonUtility.FromJson<CountryMarketTable>(Resources.Load<TextAsset>("Recovery/Data/CountryMarkets").text);return Array.Find(table.markets,m=>m.country==country);}
  public static double Grade(string country){return country=="US"?1:(Find(country)??Find("US")).grade;}
  public static string Unit(string country){return country=="US"?"$":(Find(country)??Find("US")).unit;}
 }
 public sealed class CountryProfile {
  public string CountryCode{get;private set;}
  public string ApiAppLanguage{get;private set;}
  public string CurrencyUnit=>CountryMarkets.Unit(CountryCode);
  public double ApiMultiplierUsd{get;private set;}
  public double DisplayMultiplier{get;private set;}
  public bool HasApiResult{get;private set;}
  public static CountryProfile FromCache(CityConfigCache cache){return new CountryProfile{CountryCode=cache.countryCode,ApiAppLanguage=cache.appLanguage??"",ApiMultiplierUsd=cache.multiplierUsd,DisplayMultiplier=CountryRules.EffectiveMultiplier(cache),HasApiResult=true};}
  public static CountryProfile Fallback(DeviceLocaleInfo locale){string code=CountryRules.AppCountry(locale);if(CountryRules.CountryCode(code)=="")code="US";return new CountryProfile{CountryCode=code,ApiAppLanguage="",ApiMultiplierUsd=1,DisplayMultiplier=CountryMarkets.Grade(code)};}
 }
 public static class CountryRules {
  public static string CountryCode(string value){value=(value??"").Trim().ToUpperInvariant();return Regex.IsMatch(value,"^[A-Z]{2}$")?value:"";}
  public static bool Positive(double value){return value>0&&!double.IsNaN(value)&&!double.IsInfinity(value);}
  public static string AppCountry(DeviceLocaleInfo locale){if(locale==null)return "";return string.IsNullOrEmpty(locale.country)?DeviceLocale.CountryOfLanguage(locale.language):locale.country.ToUpperInvariant();}
  public static string Query(DeviceLocaleInfo locale){string query="",country=AppCountry(locale);if(country!="")query="countryCode="+Uri.EscapeDataString(country);if(!string.IsNullOrEmpty(locale?.language))query+=(query.Length>0?"&":"")+"appLanguage="+Uri.EscapeDataString(locale.language);return query;}
  public static string Url(string baseUrl,DeviceLocaleInfo locale){string normalized=ApiEnvironment.NormalizeBaseUrl(baseUrl);if(normalized=="")return "";string query=Query(locale);return normalized+"ip/getCity"+(query.Length>0?"?"+query:"");}
  public static double EffectiveMultiplier(CityConfigCache cache){if(Positive(cache.displayMultiplier))return cache.displayMultiplier;if(cache.multiplierUsd>1&&Positive(cache.multiplierUsd))return cache.multiplierUsd;return CountryMarkets.Grade(string.IsNullOrEmpty(cache.appCountry)?cache.countryCode:cache.appCountry);}
  static double Number(JToken token){if(token==null||token.Type==JTokenType.Null)return 0;double value;return double.TryParse(token.ToString(),NumberStyles.Float,CultureInfo.InvariantCulture,out value)?value:0;}
  public static bool TryResponse(string json,long status,DeviceLocaleInfo requestLocale,long now,out CityConfigCache cache){
   cache=null;if(status!=200||string.IsNullOrWhiteSpace(json)||json.Length>1024*1024)return false;
   try{
    var root=JObject.Parse(json);
    if(root.Property("code")!=null&&Number(root["code"])!=200)return false;
    if(root.Property("success")!=null&&(root["success"].Type!=JTokenType.Boolean||!root["success"].Value<bool>()))return false;
    var payload=root["data"]==null||root["data"].Type==JTokenType.Null?root:root["data"] as JObject;if(payload==null)return false;
    string country=payload["countryCode"]?.Type==JTokenType.String?CountryCode(payload["countryCode"].Value<string>()):"";if(country=="")return false;
    double multiplier=Number(payload["multiplierUsd"]);
    cache=new CityConfigCache{sig=Query(requestLocale),appCountry=AppCountry(requestLocale),countryCode=country,appLanguage=payload["appLanguage"]?.Type==JTokenType.String?payload["appLanguage"].Value<string>().Trim().ToLowerInvariant():"",multiplierUsd=Positive(multiplier)?multiplier:0,ts=now};
    cache.displayMultiplier=EffectiveMultiplier(cache);return true;
   }catch(Exception){return false;}
  }
  public static CityConfigCache ReadCache(string json){
   if(string.IsNullOrWhiteSpace(json))return null;
   try{var cache=JsonUtility.FromJson<CityConfigCache>(json);if(cache==null||cache.ts<=0||CountryCode(cache.countryCode)=="")return null;cache.countryCode=CountryCode(cache.countryCode);cache.appCountry=CountryCode(cache.appCountry);cache.appLanguage=(cache.appLanguage??"").Trim().ToLowerInvariant();if(!Positive(cache.multiplierUsd))cache.multiplierUsd=0;if(!Positive(cache.displayMultiplier))cache.displayMultiplier=0;return cache;}catch(Exception){return null;}
  }
 }
 public sealed class CountryHttpResult {public long status;public string body,error;}
 public delegate IEnumerator CountryFetch(string url,Action<CountryHttpResult> complete);
 public sealed class CountryBootstrapOptions {
  public string baseUrl;public DeviceLocaleInfo locale;public bool preview;
  public Func<string> readCache;public Action<string> saveCache;public CountryFetch fetch;
  public Func<long> now=()=>DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
 }
 public sealed class CountryBootstrap {
  readonly CountryBootstrapOptions options;
  public bool Ready{get;private set;}
  public bool InFlight{get;private set;}
  public int RequestCount{get;private set;}
  public CountryProfile Profile{get;private set;}
  public string LastError{get;private set;}
  public CountryBootstrap(CountryBootstrapOptions options){this.options=options;Profile=CountryProfile.Fallback(options.locale);}
  public IEnumerator Initialize(){
   if(Ready)yield break;if(InFlight){while(!Ready)yield return null;yield break;}InFlight=true;
   try{
    var requestLocale=new DeviceLocaleInfo{country=options.locale?.country??"",language=options.locale?.language??"",locale=options.locale?.locale??""};
    CityConfigCache cache=null;try{cache=CountryRules.ReadCache(options.readCache?.Invoke());}catch(Exception){ }
    if(cache!=null){Profile=CountryProfile.FromCache(cache);yield break;}
    if(options.preview)yield break;
    string url=CountryRules.Url(options.baseUrl,requestLocale);
    if(url==""||options.fetch==null){LastError="Country API configuration is unavailable.";yield break;}
    RequestCount++;CountryHttpResult response=null;
    yield return options.fetch(url,value=>response=value);
    if(response==null||!string.IsNullOrEmpty(response.error)||!CountryRules.TryResponse(response.body,response.status,requestLocale,options.now(),out cache)){LastError=response?.error??"Country API did not return a valid countryCode.";yield break;}
    Profile=CountryProfile.FromCache(cache);
    try{options.saveCache?.Invoke(JsonUtility.ToJson(cache));}catch(Exception){LastError="Country result could not be saved locally.";}
   }finally{Ready=true;InFlight=false;}
  }
 }
}
