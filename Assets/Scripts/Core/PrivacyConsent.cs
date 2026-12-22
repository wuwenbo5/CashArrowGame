using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ArrowReplica {
 [Serializable] public class PrivacyPromptConfig {public string prefix,linkText,suffix,continueText,privacyPolicyUrl;}
 public static class PrivacyConsent {
  public const string PreferenceKey="privacy_agreed";
  public static bool ShouldPrompt(bool accepted,bool verificationRun){return !accepted&&!verificationRun;}
  public static bool IsValidPolicyUrl(string value){return Uri.TryCreate(value,UriKind.Absolute,out var uri)&&(uri.Scheme=="https"||uri.Scheme=="http")&&!string.IsNullOrEmpty(uri.Host);}
  public static bool Accepted {
   get {
#if UNITY_WEBGL && !UNITY_EDITOR
    int stored=ArrowReplica_ReadPrivacyConsent();if(stored>=0)return stored==1;
#endif
    return PlayerPrefs.GetInt(PreferenceKey,0)==1;
   }
  }
  public static void Accept(){
   PlayerPrefs.SetInt(PreferenceKey,1);PlayerPrefs.Save();
#if UNITY_WEBGL && !UNITY_EDITOR
   ArrowReplica_SavePrivacyConsent();
#endif
  }
#if UNITY_WEBGL && !UNITY_EDITOR
  [DllImport("__Internal")] static extern int ArrowReplica_ReadPrivacyConsent();
  [DllImport("__Internal")] static extern void ArrowReplica_SavePrivacyConsent();
#endif
 }
}
