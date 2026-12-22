using System;
using System.Collections.Generic;
namespace ArrowReplica {
 [Serializable] public class SaveData {public int schema=2,stage=1,passes,dailyPasses,totalTasks,withdrawTier=500;public float gold;public bool music=true,sound=true,vibration=true;public string language="English",day="",reviewStart="";public List<int> claimed=new List<int>();public int withdrawStage;public float playSeconds;public int loginDays=1;public string accountType="PayPal",account="",accountName="";public bool withdrawSubmitted;public bool withdrawGuideShown;public string withdrawMethod="",sharedAccount="";}
 [Serializable] public class BonusRow{public float MinMoney,MaxMoney,MinBouns,MaxBouns,QuestBouns,BtnProbability;public bool IsFixed;}
 [Serializable] public class MoneyRow{public int LeveID;public float EachArrowMoney;}
 [Serializable] public class QuestRow{public int ID,QuestType,QuestCount;public float Bonus;public bool IsDaily;}
 [Serializable] public class BonusTable{public BonusRow[] rows;public float[] stageRewards;}
 [Serializable] public class MoneyTable{public MoneyRow[] rows;}
 [Serializable] public class QuestTable{public QuestRow[] rows;}
 public static class Economy {
  public static float ArrowMoney(int stage,MoneyRow[] rows){foreach(var r in rows)if(r.LeveID==stage)return Math.Max(0,r.EachArrowMoney);return 0;}
  public static float Bonus(int stage,BonusTable table){if(table==null||table.stageRewards==null||table.stageRewards.Length==0)throw new ArgumentException("Missing stage reward configuration",nameof(table));return table.stageRewards[Math.Max(1,Math.Min(stage,table.stageRewards.Length))-1];}
  public static int QuestProgress(QuestRow r,SaveData s){return r.QuestType==0?1:r.QuestType==1?(r.IsDaily?s.dailyPasses:s.passes):0;}
  public static void Normalize(SaveData s){s.stage=Math.Max(1,s.stage);s.passes=Math.Max(0,s.passes);s.dailyPasses=Math.Max(0,s.dailyPasses);s.totalTasks=Math.Max(0,s.totalTasks);s.loginDays=Math.Max(1,s.loginDays);s.gold=float.IsNaN(s.gold)||float.IsInfinity(s.gold)?0:Math.Max(0,s.gold);s.playSeconds=float.IsNaN(s.playSeconds)||float.IsInfinity(s.playSeconds)?0:Math.Max(0,s.playSeconds);if(s.claimed==null)s.claimed=new List<int>();// ArrowTrek 提现档位：8 档升序，提现页 2 列 × 4 行按数组下标排布
  int[] tiers={500,1000,2000,3000,4000,5000,6000,8000};if(Array.IndexOf(tiers,s.withdrawTier)<0)s.withdrawTier=500;
  string[] plats={"PayPal","Cash App","mastercard","amazon"};if(Array.IndexOf(plats,s.accountType)<0)s.accountType="PayPal";
  if(s.withdrawMethod!=""&&Array.IndexOf(plats,s.withdrawMethod)<0)s.withdrawMethod="";
  if(s.account==null)s.account="";if(s.accountName==null)s.accountName="";if(s.sharedAccount==null)s.sharedAccount="";s.schema=2;}
  public static bool RefreshDay(SaveData s,string day,QuestRow[] rows){if(s.day==day)return false;if(!string.IsNullOrEmpty(s.day))s.loginDays++;s.dailyPasses=0;s.claimed.RemoveAll(id=>Array.Exists(rows,r=>r.ID==id&&r.IsDaily));s.day=day;return true;}
  public static bool CanClaim(QuestRow r,SaveData s){return !s.claimed.Contains(r.ID)&&QuestProgress(r,s)>=Math.Max(1,r.QuestCount);}
  public static float QuestBonus(QuestRow q,SaveData s,BonusRow[] rows){if(s.stage==1)return 75f;foreach(var r in rows)if(s.gold>=r.MinMoney&&s.gold<r.MaxMoney)return r.IsFixed?r.QuestBouns:q.Bonus*r.QuestBouns;return 0;}
  public static bool ClaimQuest(QuestRow q,SaveData s,BonusRow[] rows,out float amount){amount=0;if(!CanClaim(q,s))return false;amount=QuestBonus(q,s,rows);s.claimed.Add(q.ID);s.gold+=amount;s.totalTasks++;Evaluate(s);return true;}
  public static void Evaluate(SaveData s){if(s.withdrawStage==1&&s.totalTasks>=15)s.withdrawStage=2;if(s.withdrawStage==2&&s.playSeconds>=1200)s.withdrawStage=3;if(s.withdrawStage==3&&s.loginDays>=3)s.withdrawStage=4;if(s.withdrawStage==4&&s.totalTasks>=20)s.withdrawStage=5;}
 }
 public class ComboState {
  public int RewardCount,SafeCount;public float RewardTime=-1,SafeTime=-1;
  public float Reward(float now){int previous=RewardTime>=0&&now-RewardTime<=2?RewardCount:0;RewardCount=previous+1;RewardTime=now;return (float)Math.Pow(1.0594631433486938,Math.Min(12,2*(previous/5)+.2*(previous%5)));}
  public int Escape(float now){SafeCount=SafeTime>=0&&now-SafeTime<=5?SafeCount+1:1;SafeTime=now;return SafeCount<3?-1:(SafeCount-3)%6;}
  public void ResetReward(){RewardCount=0;RewardTime=-1;}
  public void ResetSafe(){SafeCount=0;SafeTime=-1;}
  public void Reset(){ResetSafe();ResetReward();}
 }
}
