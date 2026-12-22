using System;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace ArrowReplica {
 public sealed class DeviceLocaleInfo {
  public string language="",country="",locale="";
 }
 public static class DeviceLocale {
  public static DeviceLocaleInfo Read(){
#if UNITY_ANDROID && !UNITY_EDITOR
   try{using(var bridge=new AndroidJavaClass("local.arrowlogic.replica.ApiBridge")){var tag=bridge.CallStatic<string>("getDeviceLocale");if(!string.IsNullOrEmpty(tag))return Parse(tag);}}
   catch(AndroidJavaException){ }
#endif
   string name=CultureInfo.CurrentUICulture.Name;
   if(!string.IsNullOrEmpty(name))return Parse(name);
   return Parse(LanguageCode(Application.systemLanguage.ToString()));
  }
  public static DeviceLocaleInfo Parse(string tag){
   var info=new DeviceLocaleInfo{locale=tag??""};var parts=(tag??"").Replace('-','_').Split(new[]{'_'},StringSplitOptions.RemoveEmptyEntries);
   if(parts.Length==0)return info;info.language=parts[0].ToLowerInvariant();
   for(int i=parts.Length-1;i>=1;i--)if(Regex.IsMatch(parts[i],"^(?:[A-Za-z]{2}|[0-9]{3})$")){info.country=parts[i].ToUpperInvariant();break;}
   return info;
  }
  public static string CountryOfLanguage(string language){
   switch((language??"").ToLowerInvariant()){
    case "zh":return "CN";case "hi":return "IN";case "bn":return "BD";case "ur":return "PK";case "id":case "in":return "ID";
    case "ms":return "MY";case "th":return "TH";case "vi":return "VN";case "tl":case "fil":return "PH";case "pt":return "BR";
    case "ru":return "RU";case "ja":return "JP";case "ko":return "KR";case "tr":return "TR";case "kk":return "KZ";
    case "es":return "MX";case "ar":return "EG";case "af":return "ZA";default:return "";
   }
  }
  static string LanguageCode(string language){
   switch(language){case "English":return "en";case "Chinese":case "ChineseSimplified":case "ChineseTraditional":return "zh";case "Japanese":return "ja";case "Korean":return "ko";case "Indonesian":return "id";case "Portuguese":return "pt";case "German":return "de";case "Spanish":return "es";case "French":return "fr";case "Russian":return "ru";case "Thai":return "th";case "Vietnamese":return "vi";case "Turkish":return "tr";case "Arabic":return "ar";default:return "";}
  }
 }
}
