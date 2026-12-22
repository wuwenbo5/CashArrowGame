using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
 public static class CountryMoney {
  public static string Coins(double amount){return Coins(amount,CountryService.Current);}
  public static string Coins(double amount,CountryProfile profile){return profile.CurrencyUnit+(amount*profile.DisplayMultiplier).ToString("F2",CultureInfo.InvariantCulture);}
  public static string Tier(double amount){var profile=CountryService.Current;return profile.CurrencyUnit+(amount*profile.DisplayMultiplier).ToString("#,0.##",CultureInfo.InvariantCulture);}
  public static string Real(double amount,string currency){
   string unit;
   switch((currency??"USD").ToUpperInvariant()){
    case "USD":unit="$";break;case "INR":unit="₹";break;case "IDR":unit="Rp";break;case "BRL":unit="R$";break;case "EUR":unit="€";break;
    case "GBP":unit="£";break;case "JPY":unit="円";break;case "KRW":unit="₩";break;default:unit=(currency??"USD")+" ";break;
   }
   return unit+amount.ToString("F2",CultureInfo.InvariantCulture);
  }
  public static void Set(Text label,string value){
   if(!label)return;label.text=value;
   if(label.font){foreach(char glyph in value)if(!char.IsWhiteSpace(glyph)&&!char.IsControl(glyph)&&!label.font.HasCharacter(glyph)){label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");break;}}
  }
 }
}
