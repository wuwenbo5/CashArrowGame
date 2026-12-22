using System;
using System.Collections;
using ArrowReplica;
using UnityEngine;

public static class CountryConfigVerification {
 static void Drain(IEnumerator flow){while(flow.MoveNext())if(flow.Current is IEnumerator nested)Drain(nested);}
 static IEnumerator Reply(CountryHttpResult response,Action<CountryHttpResult> done){yield return null;done(response);}
 public static void Run(Action<bool,string> check){
  const string valid="{\"code\":200,\"data\":{\"countryCode\":\"in\",\"appLanguage\":\"HI\",\"multiplierUsd\":50}}";
  var india=DeviceLocale.Parse("en-IN");var indonesian=DeviceLocale.Parse("id-ID");
  check(india.language=="en"&&india.country=="IN","country locale preserves an English language with an Indian region");
  check(DeviceLocale.Parse("zh_Hant_TW").country=="TW"&&DeviceLocale.Parse("en_US_POSIX").country=="US"&&DeviceLocale.Parse("es-419").country=="419","country locale distinguishes script variants from region suffixes");
  check(DeviceLocale.CountryOfLanguage("hi")=="IN"&&DeviceLocale.CountryOfLanguage("in")=="ID"&&DeviceLocale.CountryOfLanguage("en")=="","country language fallback preserves the reference mapping without assuming English is US");
  check(CountryRules.Query(india)=="countryCode=IN&appLanguage=en"&&CountryRules.Query(DeviceLocale.Parse("hi"))=="countryCode=IN&appLanguage=hi","country GET query uses the system region then language in reference order");
  check(CountryRules.Query(DeviceLocale.Parse("en"))=="appLanguage=en"&&CountryRules.Url(ApiEnvironment.TestBaseUrl,new DeviceLocaleInfo{})==ApiEnvironment.TestBaseUrl+"ip/getCity","country request omits unavailable region and language parameters");
  check(CountryRules.Url("",india)=="","country request rejects an unavailable API environment");
  CityConfigCache cache;
  check(CountryRules.TryResponse(valid,200,india,123456789,out cache)&&cache.countryCode=="IN"&&cache.appLanguage=="hi"&&cache.multiplierUsd==50,"country response accepts and normalizes the wrapped API profile");
  string saved=JsonUtility.ToJson(cache);var profile=CountryProfile.FromCache(cache);
  check(cache.sig=="countryCode=IN&appLanguage=en"&&cache.appCountry=="IN"&&cache.ts==123456789&&profile.DisplayMultiplier==50,"country profile freezes the requesting market and API display multiplier");
  check(CountryMoney.Coins(10,profile)=="₹500.00"&&CountryMoney.Real(99,"INR")=="₹99.00","country multiplier changes virtual coin display but never real payment prices");
  var balance=new SaveData{gold=25,withdrawTier=500};string displayed=CountryMoney.Coins(balance.gold,profile);check(balance.gold==25&&balance.withdrawTier==500&&displayed=="₹1250.00","country display formatting leaves saved balances and tier thresholds unchanged");
  check(CountryRules.TryResponse("{\"countryCode\":\"ID\",\"appLanguage\":\"id\",\"multiplierUsd\":\"1\"}",200,indonesian,123456789,out cache)&&CountryProfile.FromCache(cache).DisplayMultiplier==20000,"country flat response and numeric string multiplier use the install-market display grade");
  check(CountryRules.TryResponse("{\"code\":\"200\",\"success\":true,\"data\":{\"countryCode\":\"SG\"}}",200,DeviceLocale.Parse("en-US"),123456789,out cache)&&CountryProfile.FromCache(cache).CountryCode=="SG"&&CountryProfile.FromCache(cache).CurrencyUnit=="$","country response retains unconfigured markets and falls back only when looking up presentation");
  check(CountryRules.TryResponse("{\"countryCode\":\"IN\"}",200,india,123456789,out cache)&&cache.multiplierUsd==0&&CountryProfile.FromCache(cache).DisplayMultiplier==10,"missing API multiplier uses the installation market display fallback");
  foreach(string invalid in new[]{"not json","{}","{\"code\":500,\"data\":{\"countryCode\":\"US\"}}","{\"success\":false,\"countryCode\":\"US\"}","{\"success\":\"true\",\"countryCode\":\"US\"}","{\"data\":{\"countryCode\":\"\"}}","{\"countryCode\":\"invalid\"}"})
   check(!CountryRules.TryResponse(invalid,200,india,123456789,out cache),"country failure or malformed body is not a successful cache: "+invalid);
  check(!CountryRules.TryResponse(valid,503,india,123456789,out cache),"country non-200 HTTP response is not cached as US");
  foreach(string multiplier in new[]{"\"NaN\"","\"Infinity\"","-1","0"})check(CountryRules.TryResponse("{\"countryCode\":\"US\",\"multiplierUsd\":"+multiplier+"}",200,DeviceLocale.Parse("en-US"),123456789,out cache)&&CountryProfile.FromCache(cache).DisplayMultiplier==1,"country invalid multiplier retains safe local display grade: "+multiplier);
  cache=CountryRules.ReadCache(saved);check(cache!=null&&CountryProfile.FromCache(cache).DisplayMultiplier==50&&cache.appLanguage=="hi"&&cache.countryCode=="IN","country cache restores the entire country language multiplier profile");
  check(CountryRules.ReadCache("broken")==null&&CountryRules.ReadCache("{\"countryCode\":\"US\",\"ts\":0}")==null,"corrupt or timestamp-free country caches require a fresh request");

  int calls=0,writes=0;string persisted="";DeviceLocaleInfo mutableLocale=DeviceLocale.Parse("en-IN");
  var options=new CountryBootstrapOptions{baseUrl=ApiEnvironment.TestBaseUrl,locale=mutableLocale,readCache=()=>"",saveCache=value=>{writes++;persisted=value;},now=()=>123456789,fetch=(url,done)=>{calls++;return Reply(new CountryHttpResult{status=200,body=valid},done);}};
  var first=new CountryBootstrap(options);var active=first.Initialize();check(active.MoveNext()&&first.InFlight&&!first.Ready,"country bootstrap waits for the first API request before marking ready");
  var duplicate=first.Initialize();check(duplicate.MoveNext()&&first.RequestCount==1,"concurrent country initialization joins the existing request");
  mutableLocale.country="ID";mutableLocale.language="id";Drain((IEnumerator)active.Current);Drain(active);Drain(duplicate);
  check(first.Ready&&first.Profile.HasApiResult&&calls==1&&writes==1&&first.Profile.CountryCode=="IN"&&CountryRules.ReadCache(persisted).appCountry=="IN","country initialization saves once and retains the locale captured when the request began");
  Drain(first.Initialize());check(calls==1&&writes==1,"completed country initialization does not request twice in one session");
  var cached=new CountryBootstrap(new CountryBootstrapOptions{baseUrl=ApiEnvironment.TestBaseUrl,locale=indonesian,readCache=()=>persisted,saveCache=value=>writes++,fetch=(url,done)=>{calls++;return Reply(null,done);}});Drain(cached.Initialize());
  check(cached.Ready&&cached.RequestCount==0&&calls==1&&cached.Profile.CountryCode=="IN"&&cached.Profile.ApiAppLanguage=="hi"&&cached.Profile.DisplayMultiplier==50,"permanent country cache ignores changed system language and region on next startup");
  var preview=new CountryBootstrap(new CountryBootstrapOptions{baseUrl=ApiEnvironment.TestBaseUrl,locale=DeviceLocale.Parse("en-US"),preview=true,readCache=()=>"",saveCache=value=>writes++,fetch=(url,done)=>{calls++;return Reply(null,done);}});Drain(preview.Initialize());
  check(preview.Ready&&!preview.Profile.HasApiResult&&preview.RequestCount==0&&calls==1&&writes==1,"browser preview skips the country API without creating a fake successful cache");
  foreach(var failure in new[]{new CountryHttpResult{error="timeout"},new CountryHttpResult{status=403,body=valid},new CountryHttpResult{status=500,body=valid},new CountryHttpResult{status=200,body="{}"}}){
   int savedFailures=0;var retryOptions=new CountryBootstrapOptions{baseUrl=ApiEnvironment.TestBaseUrl,locale=india,readCache=()=>"",saveCache=value=>savedFailures++,fetch=(url,done)=>Reply(failure,done)};
   var offline=new CountryBootstrap(retryOptions);Drain(offline.Initialize());check(offline.Ready&&!offline.Profile.HasApiResult&&offline.Profile.CountryCode=="IN"&&savedFailures==0,"country request failure unblocks gameplay using device fallback without persisting failure");
   retryOptions.fetch=(url,done)=>Reply(new CountryHttpResult{status=200,body=valid},done);var nextLaunch=new CountryBootstrap(retryOptions);Drain(nextLaunch.Initialize());check(nextLaunch.Profile.HasApiResult&&savedFailures==1,"next launch can retry a previously failed country request");
  }
  var missing=new CountryBootstrap(new CountryBootstrapOptions{baseUrl="",locale=india,readCache=()=>"",fetch=(url,done)=>{calls++;return Reply(null,done);}});Drain(missing.Initialize());check(missing.Ready&&missing.RequestCount==0&&calls==1,"missing Android base URL sends no country request and does not block startup");
 }
}
