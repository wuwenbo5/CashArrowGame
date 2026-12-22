using System;
using UnityEngine;
using UnityEngine.UI;

namespace ArrowReplica {
 // Rebuilds the DOTween timeline of the original UIGameSettlement without adding a tween library.
 // Source methods: UIGameSettlement.OnCreate / OnRefresh / PrepareIntroVisuals / OnShowAnimation /
 // OnCloseAnimation / <OnShowAnimation>b__31_0 (libil2cpp.so, base-analysis-20261130 evidence).
 // Timeline (stage 1 has no ad buttons in this replica):
 //   root scale 0 -> 1, 0.2s OutBack (scaled time)
 //   light alpha 0 -> 1, 0.35s, then money 0.35s, title 0.30s, claim 0.30s (OutQuad, unscaled time)
 //   money scale breathes 1 <-> 1.05, 0.8s each way, InOutSine, forever (unscaled time)
 //   light spins 0 -> -360 degrees over 6s, linear, forever (scaled time, started on refresh)
 //   close: current scale -> 0, 0.2s InBack (scaled time)
 public class SettlementAnimation:MonoBehaviour {
  public const float PopDuration=.2f;
  public const float LightFadeDuration=.35f;
  public const float MoneyFadeDuration=.35f;
  public const float TitleFadeDuration=.30f;
  public const float ClaimFadeDuration=.30f;
  public const float LightSpinDuration=6f;
  public const float LightSpinDegrees=-360f;
  public const float BreathDuration=.8f;
  public const float BreathScale=1.05f;
  public const float CloseDuration=.2f;

  enum Phase { Pop, Fade, Settled, Closing, Done }

  RectTransform root,lightRect,moneyRect,titleRect,claimRect;
  CanvasGroup lightGroup,moneyGroup,titleGroup,claimGroup;
  CanvasGroup[] fadeGroups;
  float[] fadeDurations;
  Phase phase;
  float phaseTime,rotationTime,breathTime;
  bool primed;
  int fadeIndex;
  Vector3 breathBaseScale,closeFromScale;
  Action onClosed;

  public float RootScale=>root?root.localScale.x:0f;
  public float LightAlpha=>lightGroup?lightGroup.alpha:0f;
  public float MoneyAlpha=>moneyGroup?moneyGroup.alpha:0f;
  public float TitleAlpha=>titleGroup?titleGroup.alpha:0f;
  public float ClaimAlpha=>claimGroup?claimGroup.alpha:0f;
  public float LightAngle=>lightRect?lightRect.localEulerAngles.z:0f;
  public float MoneyScale=>moneyRect?moneyRect.localScale.x:0f;
  public bool Popping=>phase==Phase.Pop;
  public bool Fading=>phase==Phase.Fade;
  public bool BreatheActive=>phase==Phase.Settled;
  public bool IntroComplete=>phase==Phase.Settled||phase==Phase.Closing||phase==Phase.Done;
  public bool Closing=>phase==Phase.Closing;
  public bool Finished=>phase==Phase.Done;
  public RectTransform Root=>root;

  public void Initialize(GameObject panel){
   root=(RectTransform)panel.transform;
   lightRect=Find(panel,"m_imgLight");moneyRect=Find(panel,"m_tfMoney");titleRect=Find(panel,"m_goTittle");claimRect=Find(panel,"m_btnClaim");
   lightGroup=GetOrAdd(lightRect);moneyGroup=GetOrAdd(moneyRect);titleGroup=GetOrAdd(titleRect);claimGroup=GetOrAdd(claimRect);
   // The order follows the three FadeGroup calls in the original OnShowAnimation.
   fadeGroups=new[]{lightGroup,moneyGroup,titleGroup,claimGroup};
   fadeDurations=new[]{LightFadeDuration,MoneyFadeDuration,TitleFadeDuration,ClaimFadeDuration};
   // PrepareIntroVisuals: every group starts invisible.
   foreach(var g in fadeGroups)if(g)g.alpha=0f;
   // OnRefresh started the light rotation as soon as the panel refreshed.
   rotationTime=0f;
   if(lightRect)lightRect.localRotation=Quaternion.identity;
   // OnShowAnimation: StopIntroAnimation then reset the root to zero before the OutBack pop.
   root.localScale=Vector3.zero;
   phase=Phase.Pop;phaseTime=0f;fadeIndex=0;
  }

  static RectTransform Find(GameObject panel,string name){var t=OriginalUi.Find(panel.transform,name);return t?(RectTransform)t:null;}
  static CanvasGroup GetOrAdd(RectTransform target){
   if(!target)return null;
   var group=target.GetComponent<CanvasGroup>();
   return group?group:target.gameObject.AddComponent<CanvasGroup>();
  }

  // DOTween.Ease curves used by the original tweens.
  public static float OutBack(float t){const float c1=1.70158f,c3=c1+1f;t-=1f;return 1f+c3*t*t*t+c1*t*t;}
  public static float InBack(float t){const float c1=1.70158f,c3=c1+1f;return c3*t*t*t-c1*t*t;}
  public static float OutQuad(float t){return 1f-(1f-t)*(1f-t);}
  public static float InOutSine(float t){return -(Mathf.Cos(Mathf.PI*t)-1f)*.5f;}

  public void Close(Action closed){
   if(phase==Phase.Closing||phase==Phase.Done)return;
   onClosed=closed;
   closeFromScale=root?root.localScale:Vector3.zero;
   phase=Phase.Closing;phaseTime=0f;
  }

  void Update(){
   if(!root)return;
   // The first frame after creating the confetti camera/RenderTexture can be long; do not let that
   // frame's deltaTime fast-forward the intro that was requested at the same moment.
   if(!primed){primed=true;return;}
   float scaled=Time.deltaTime,unscaled=Time.unscaledDeltaTime;
   if(phase==Phase.Pop){
    phaseTime+=scaled;
    float u=Mathf.Clamp01(phaseTime/PopDuration);
    root.localScale=Vector3.one*OutBack(u);
    if(u>=1f){root.localScale=Vector3.one;phase=Phase.Fade;phaseTime=0f;}
   }else if(phase==Phase.Fade){
    phaseTime+=unscaled;
    while(fadeIndex<fadeGroups.Length){
     float duration=fadeDurations[fadeIndex];
     if(phaseTime<duration){
      if(fadeGroups[fadeIndex])fadeGroups[fadeIndex].alpha=OutQuad(phaseTime/duration);
      break;
     }
     phaseTime-=duration;
     if(fadeGroups[fadeIndex])fadeGroups[fadeIndex].alpha=1f;
     fadeIndex++;
    }
    if(fadeIndex>=fadeGroups.Length){phase=Phase.Settled;phaseTime=0f;breathTime=0f;breathBaseScale=moneyRect?moneyRect.localScale:Vector3.one;}
   }else if(phase==Phase.Settled){
    // <OnShowAnimation>b__31_0: TransformExts.DOBreathe(m_tfMoney, 1.05, 0.8, 0, true)
    breathTime+=unscaled;
    float cycle=Mathf.Repeat(breathTime,BreathDuration*2f);
    float k=cycle<BreathDuration?InOutSine(cycle/BreathDuration):1f-InOutSine((cycle-BreathDuration)/BreathDuration);
    if(moneyRect)moneyRect.localScale=breathBaseScale*(1f+(BreathScale-1f)*k);
   }else if(phase==Phase.Closing){
    phaseTime+=scaled;
    float u=Mathf.Clamp01(phaseTime/CloseDuration);
    // DOTween DOScale(from current -> Vector3.zero).SetEase(InBack) interpolates
    // from + (to - from) * ease. With from=closeFromScale and to=zero that is
    // closeFromScale * (1 - InBack(u)). (Multiplying by InBack(u) directly made the popup
    // snap to zero then grow back to full size for a frame: the reported dark flash.)
    root.localScale=closeFromScale*(1f-InBack(u));
    if(u>=1f){
     root.localScale=Vector3.zero;phase=Phase.Done;
     var callback=onClosed;onClosed=null;
     if(callback!=null)callback();
     return;
    }
   }else return;
   // OnRefresh: m_imgLight.transform.DOLocalRotate(Vector3(0,0,-360), 6, LocalAxisAdd).SetEase(Linear).SetLoops(-1)
   if(lightRect){rotationTime+=scaled;lightRect.localRotation=Quaternion.Euler(0f,0f,LightSpinDegrees*Mathf.Repeat(rotationTime/LightSpinDuration,1f));}
  }
 }
}
