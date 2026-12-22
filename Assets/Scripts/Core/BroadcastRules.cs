using System;
using System.Globalization;

namespace ArrowReplica {
 [Serializable] public class BroadcastNamesTable {public string[] rows;}
 [Serializable] public class BroadcastLanguageTable {public BroadcastLanguageRow[] rows;}
 [Serializable] public class BroadcastTables {public BroadcastNamesTable RandomNames;public BroadcastLanguageTable Language;}
 [Serializable] public class BroadcastLanguageRow {
  public string ID,ChineseSimplified,ChineseTraditional,English,Japanese,Korean,Indonesian,Portuguese,Deutsch,Español;
  public string Value(string language){
   string value;
   switch(language){
    case "ChineseSimplified":value=ChineseSimplified;break;
    case "ChineseTraditional":value=ChineseTraditional;break;
    case "Japanese":value=Japanese;break;
    case "Korean":value=Korean;break;
    case "Indonesian":value=Indonesian;break;
    case "Portuguese":value=Portuguese;break;
    case "Deutsch":value=Deutsch;break;
    case "Español":value=Español;break;
    default:value=English;break;
   }
   return string.IsNullOrEmpty(value)?English:value;
  }
 }
 public static class BroadcastRules {
  public static readonly int[] Amounts={500,1000,2500};
  public static string MaskName(string name){
   if(string.IsNullOrWhiteSpace(name))return "Pla***r";
   name=name.Trim();
   if(name.Length<=2)return name+"***";
   return (name.Length<=5?name.Substring(0,1):name.Substring(0,3))+"***"+name[name.Length-1];
  }
  public static string PickName(string[] names,Random random){
   if(names!=null&&names.Length>0)for(int i=0;i<8;i++){string name=names[random.Next(names.Length)];if(!string.IsNullOrWhiteSpace(name))return MaskName(name);}
   return MaskName("Player");
  }
  public static string Localized(BroadcastTables tables,string id,string language){
   if(tables!=null&&tables.Language!=null&&tables.Language.rows!=null)
    foreach(var row in tables.Language.rows)if(row.ID==id)return row.Value(language);
   return id=="common_CurrencyFormat"?"${0:F2}":"Congratulations {0} on successfully withdrawing <color=#ff0000>{1}!</color>";
  }
  public static string Message(string maskedName,int amount,string template,string currencyFormat){
   string currency=string.Format(CultureInfo.InvariantCulture,currencyFormat,(double)amount);
   return string.Format(CultureInfo.InvariantCulture,template,maskedName,currency);
  }
 }

 // Original home ticker: hold, slide up, swap below the mask, then slide into place.
 public class BroadcastClock {
  public const double StaySeconds=10,ScrollSeconds=.35,SwapAt=StaySeconds+ScrollSeconds,CycleSeconds=StaySeconds+2*ScrollSeconds;
  public double Elapsed{get;private set;}
  bool swapped;
  public void Reset(){Elapsed=0;swapped=false;}
  public int Advance(double delta){
   int changes=0;
   while(delta>0){
    double step=Math.Min(delta,CycleSeconds-Elapsed);
    Elapsed+=step;delta-=step;
    if(!swapped&&Elapsed>=SwapAt){swapped=true;changes++;}
    if(Elapsed>=CycleSeconds){Elapsed=0;swapped=false;}
   }
   return changes;
  }
  public float Offset(float distance){
   if(Elapsed<=StaySeconds)return 0;
   if(Elapsed<SwapAt){float t=(float)((Elapsed-StaySeconds)/ScrollSeconds);return distance*t*t;}
   float u=(float)((Elapsed-SwapAt)/ScrollSeconds);return -distance*(1-u)*(1-u);
  }
 }
}
