using System;

namespace ArrowReplica {
 public static class WithdrawalGuideRules {
  public const double Threshold=500;
  public static bool Eligible(double coins,bool alreadyShown,bool withdrawalEnabled,bool idleHome){
   return !alreadyShown&&withdrawalEnabled&&idleHome&&!double.IsNaN(coins)&&!double.IsInfinity(coins)&&coins>Threshold;
  }
 }
}
