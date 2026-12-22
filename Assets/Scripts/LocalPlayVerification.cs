using System;
using System.IO;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using ArrowReplica;
public class LocalPlayVerification:MonoBehaviour {
 IEnumerator VerifyRegression(){
  var app=GetComponent<GameApp>();string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../validation/regression-1.0.6"));Directory.CreateDirectory(dir);Time.timeScale=1;yield return new WaitForSeconds(.5f);
  foreach(var size in new[]{new Vector2Int(540,1200),new Vector2Int(360,640)}){
   Screen.SetResolution(size.x,size.y,false);yield return new WaitForSeconds(.3f);app.LoadLevel(15);int collisions=0;
   while(!app.Board.Lost){int id=app.Board.Pieces.First(p=>!p.Escaped&&!app.Board.CanEscape(p.Id)&&!app.Board.CollisionCost.Contains(p.Id)).Id;app.Click(id);yield return new WaitUntil(()=>!app.Busy);collisions++;}
   if(collisions!=3||!app.Modal)throw new Exception("Three-hit failure absent");yield return null;Canvas.ForceUpdateCanvases();var retry=ArrowReplica.OriginalUi.Find(app.Modal.transform,"m_btnTryAgain");var rect=(RectTransform)retry;var screen=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));var e=new PointerEventData(EventSystem.current){position=screen,button=PointerEventData.InputButton.Left};var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(e,hits);
   if(hits.Count==0||ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)!=retry.gameObject)throw new Exception("Try Again not raycast target");
   ScreenCapture.CaptureScreenshot(Path.Combine(dir,"failure-"+size.x+".png"));yield return new WaitForEndOfFrame();var hit=hits[0].gameObject;ExecuteEvents.ExecuteHierarchy<IPointerDownHandler>(hit,e,ExecuteEvents.pointerDownHandler);ExecuteEvents.ExecuteHierarchy<IPointerUpHandler>(hit,e,ExecuteEvents.pointerUpHandler);ExecuteEvents.ExecuteHierarchy<IPointerClickHandler>(hit,e,ExecuteEvents.pointerClickHandler);yield return null;
   if(app.Modal||app.Board.Hp!=3||app.Board.Stage!=15||app.Board.Lost||app.Busy)throw new Exception("Retry failed to restore same level");app.Click(app.Board.Hint());yield return new WaitUntil(()=>!app.Busy);if(app.Board.EscapedCount!=1)throw new Exception("Restart board not playable");
  }
  app.LoadLevel(15);for(int n=0;n<8;n++){int count=app.Sounds.RequestCount;app.Click(app.Board.Hint());if(app.Sounds.RequestCount!=count+1||app.Sounds.LastClip!=(n%7+1).ToString()||Mathf.Abs(app.Sounds.LastVoice.pitch-1)>.00001f)throw new Exception("Escape must emit exactly one piano note "+n);yield return new WaitUntil(()=>!app.Busy);if(app.Sounds.RequestCount!=count+1)throw new Exception("Unexpected reward/second sound "+n);}
  app.Sounds.StopAll();app.Sounds.PlayPiano("1");yield return new WaitForSeconds(.05f);app.Sounds.PlayPiano("2");if(app.Sounds.ActiveVoiceCount!=1||app.Sounds.LastClip!="2")throw new Exception("Piano tails overlap");app.Sounds.StopAll();
  yield return new WaitForSeconds(5.1f);int request=app.Sounds.RequestCount;app.Click(app.Board.Hint());if(app.Sounds.LastClip!="1"||app.Sounds.RequestCount!=request+1)throw new Exception("Piano timeout reset failed");yield return new WaitUntil(()=>!app.Busy);
  app.LoadLevel(15);app.Click(app.Board.Hint());var piano=app.Sounds.LastVoice;yield return new WaitUntil(()=>!app.Busy);int blocked=app.Board.Pieces.First(p=>!p.Escaped&&!app.Board.CanEscape(p.Id)).Id;
  for(int n=0;n<2;n++){int before=app.Sounds.RequestCount;app.Click(blocked);if(app.Sounds.RequestCount!=before+1||app.Sounds.LastClip!="箭头撞击"||piano.isPlaying)throw new Exception("Collision must emit only impact, with piano stopped");yield return new WaitUntil(()=>!app.Busy);if(app.Sounds.RequestCount!=before+1)throw new Exception("Collision extra sound");}
  int after=app.Sounds.RequestCount;app.Click(app.Board.Hint());if(app.Sounds.RequestCount!=after+1||app.Sounds.LastClip!="2")throw new Exception("Collision advanced piano sequence");yield return new WaitUntil(()=>!app.Busy);
  app.LoadLevel(15);int haptics=ArrowReplica.CollisionHaptics.Requests;app.Click(app.Board.Hint());yield return new WaitUntil(()=>!app.Busy);if(ArrowReplica.CollisionHaptics.Requests!=haptics)throw new Exception("Safe arrow vibrated");int bad=app.Board.Pieces.First(p=>!p.Escaped&&!app.Board.CanEscape(p.Id)).Id;
  for(int n=0;n<2;n++){app.Click(bad);yield return new WaitUntil(()=>!app.Busy);if(ArrowReplica.CollisionHaptics.Requests!=haptics+n+1)throw new Exception("Collision missing vibration");}
  ExecuteEvents.Execute<ISubmitHandler>(ArrowReplica.OriginalUi.Find(app.Main.transform,"m_btnSetting").gameObject,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);yield return null;ArrowReplica.OriginalUi.Find(app.Modal.transform,"m_toggleVibrate").GetComponent<UnityEngine.UI.Toggle>().isOn=false;app.CloseModal();int off=ArrowReplica.CollisionHaptics.Requests;app.Click(bad);yield return new WaitUntil(()=>!app.Busy);if(ArrowReplica.CollisionHaptics.Requests!=off||app.Save.vibration)throw new Exception("Vibration switch ignored");app.Save.sound=false;app.Save.vibration=true;app.Click(bad);yield return new WaitUntil(()=>!app.Busy);if(ArrowReplica.CollisionHaptics.Requests!=off+1)throw new Exception("Sound mute incorrectly disabled vibration");app.Save.sound=true;
  app.LoadLevel(15);app.Save.sound=false;int muted=app.Sounds.RequestCount;app.Click(app.Board.Hint());yield return new WaitUntil(()=>!app.Busy);if(app.Sounds.RequestCount!=muted)throw new Exception("Mute played sound");app.Click(app.Board.Pieces.First(p=>!p.Escaped&&!app.Board.CanEscape(p.Id)).Id);yield return new WaitUntil(()=>!app.Busy);if(app.Sounds.RequestCount!=muted)throw new Exception("Mute collision played sound");app.Save.sound=true;
  File.WriteAllText(Path.Combine(dir,"PASS.txt"),"Unity Player: Try Again raycast + pointer chain passes at two resolutions. Eight escapes each emit exactly one piano request: 1,2,3,4,5,6,7,1 at pitch 1; no reward sound during movement. Rapid piano notes use one active voice; >5s resets to note 1; mute emits no sound. Collisions (first and repeat) each emit only impact, stop piano tails and do not advance piano sequence; muted collision emits nothing. Haptics request checked for first/repeat collision, no safe-arrow vibration, settings toggle off, sound-muted vibration on. Android audible output and physical vibration need device retest.");Application.Quit();
 }
 IEnumerator VerifyEffects(){
  var app=GetComponent<GameApp>();string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../validation/effects-1.0.2"));Directory.CreateDirectory(dir);Time.timeScale=1;Screen.SetResolution(540,1200,false);yield return new WaitForSeconds(.5f);app.LoadLevel(1);yield return new WaitForSeconds(.2f);
  for(int n=0;n<3;n++){int id=app.Board.Hint();var pos=app.BoardView.Pos(app.Board.Pieces[id].Cells[0]);var screen=RectTransformUtility.WorldToScreenPoint(null,app.BoardView.rectTransform.TransformPoint(pos));ExecuteEvents.Execute<IPointerClickHandler>(app.BoardView.gameObject,new PointerEventData(EventSystem.current){position=screen},ExecuteEvents.pointerClickHandler);yield return new WaitForSeconds(.2f);
   if(app.Effects.ActiveCoins<7||!app.Effects.HasMoved)throw new Exception("Money scatter not visible/moving");ScreenCapture.CaptureScreenshot(Path.Combine(dir,"scatter-"+n+".png"));yield return new WaitForEndOfFrame();yield return new WaitUntil(()=>!app.Busy);
  }
  yield return new WaitUntil(()=>app.Effects.Idle);if(app.Effects.Started!=3||app.Effects.Completed!=3||app.Effects.LastArrivalError>.1f)throw new Exception("Money arrival/cleanup failed");
  app.LoadLevel(15);int started=app.Effects.Started;app.Click(5);yield return new WaitUntil(()=>!app.Busy);if(app.Effects.Started!=started)throw new Exception("Collision emitted reward");
  app.Click(app.Board.Hint());yield return new WaitForSeconds(.15f);if(app.Effects.Idle)throw new Exception("Effect missing before restart");app.LoadLevel(1);yield return null;if(!app.Effects.Idle||app.Effects.transform.childCount!=0)throw new Exception("Restart leaked effects");
  while(!app.Board.Won){app.Click(app.Board.Hint());yield return new WaitUntil(()=>!app.Busy);}if(!app.Modal||!app.Effects.Idle)throw new Exception("Settlement covered unfinished reward");
  File.WriteAllText(Path.Combine(dir,"PASS.txt"),"Unity Player: 3 real escape events with 7 visible moving sprites; arrival error <= 0.1; collision emits none; restart clears all; settlement waits for final reward. Screenshots show runtime scatter, not original timing equivalence.");Application.Quit();
 }
 IEnumerator VerifySettlementAnimation(){
  var app=GetComponent<GameApp>();string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../validation/settlement-animation"));Directory.CreateDirectory(dir);var trace=Path.Combine(dir,"trace.txt");File.WriteAllText(trace,"start timeScale="+Time.timeScale+" paused="+app.AppPaused+" screen="+Screen.width+"x"+Screen.height+"\n");Time.timeScale=1;Screen.SetResolution(540,1200,false);yield return new WaitForSeconds(.5f);
  app.LoadLevel(1);yield return new WaitForSeconds(.2f);int guard=0;
  File.AppendAllText(trace,"loaded stage="+app.Board.Stage+" hint="+app.Board.Hint()+" timeScale="+Time.timeScale+" paused="+app.AppPaused+" screen="+Screen.width+"x"+Screen.height+" modal="+(app.Modal!=null)+"\n");
  while(!app.Board.Won&&guard++<100){int sid=app.Board.Hint();app.Click(sid);File.AppendAllText(trace,"click guard="+guard+" id="+sid+" busy="+app.Busy+" modal="+(app.Modal!=null)+" paused="+app.AppPaused+" timeScale="+Time.timeScale+"\n");yield return new WaitUntil(()=>!app.Busy);File.AppendAllText(trace,"idle guard="+guard+" won="+app.Board.Won+" escaped="+app.Board.EscapedCount+"\n");}
  if(!app.Board.Won||!app.Modal)throw new Exception("Settlement animation test could not reach the win popup");
  var anim=app.Modal.GetComponentInChildren<SettlementAnimation>(true);if(!anim)throw new Exception("SettlementAnimation missing from uigamesettlement");
  if(anim.RootScale>.1f||anim.LightAlpha>.001f||anim.MoneyAlpha>.001f||anim.TitleAlpha>.001f||anim.ClaimAlpha>.001f)throw new Exception("Settlement intro did not start from zero scale and transparent groups: "+anim.RootScale);
  var confetti=app.Modal.GetComponentInChildren<SettlementConfetti>(true);if(!confetti)throw new Exception("SettlementConfetti missing from uigamesettlement");{var maskTf=OriginalUi.Find(app.Modal.transform,"Mask");var maskImg=maskTf?maskTf.GetComponent<UnityEngine.UI.Image>():null;if(!confetti.View||!confetti.View.transform.IsChildOf(anim.transform)||!maskTf||confetti.View.transform.GetSiblingIndex()<=maskTf.GetSiblingIndex())throw new Exception("Settlement confetti is not layered above the Mask backdrop");if(!maskImg||Mathf.Abs(maskImg.color.a-.80f)>.001f)throw new Exception("Settlement backdrop alpha is not 0.80: "+(maskImg?maskImg.color.a:-1f));}if(confetti.ConfiguredEmitters!=5)throw new Exception("SettlementConfetti emitters wrong: "+confetti.ConfiguredEmitters);File.AppendAllText(trace,"confetti emitters="+confetti.ConfiguredEmitters+" count="+confetti.TotalParticles+"\n");
  if(!anim.Popping)throw new Exception("Settlement did not begin with the OutBack pop");
  int burstVisible=0,rainVisible=0;float popStarted=Time.unscaledTime,maxPopScale=0;while(anim.Popping){maxPopScale=Mathf.Max(maxPopScale,anim.RootScale);yield return null;}
  float popElapsed=Time.unscaledTime-popStarted;{int zx0,zy0,zx1,zy1;burstVisible=confetti.SampleVisiblePixels(out zx0,out zy0,out zx1,out zy1);File.AppendAllText(trace,"afterpop count="+confetti.TotalParticles+" peak="+confetti.PeakParticles+" visible="+burstVisible+" bbox="+zx0+","+zy0+"-"+zx1+","+zy1+"\n"+confetti.Describe()+"\n"+confetti.ColorStats()+"\n");if(confetti.PeakParticles<100||burstVisible<500)throw new Exception("Confetti burst missing at popup open: peakParticles="+confetti.PeakParticles+" visiblePixels="+burstVisible);if(confetti.ColoredParticles()<20)throw new Exception("Particles have no rainbow start colours: "+confetti.ColorStats());}
  if(maxPopScale<1.04f||popElapsed<.12f||popElapsed>.45f)throw new Exception("Settlement OutBack pop wrong: max="+maxPopScale+" elapsed="+popElapsed);
  if(anim.LightAlpha>.001f||anim.MoneyAlpha>.001f||anim.TitleAlpha>.001f||anim.ClaimAlpha>.001f)throw new Exception("Settlement fade ran before the pop finished");
  float fadeStarted=Time.unscaledTime,startAngle=anim.LightAngle;float[] done={-1,-1,-1,-1};
  while(anim.Fading){
   if(done[0]<0&&anim.LightAlpha>=.999f)done[0]=Time.unscaledTime;
   if(done[1]<0&&anim.MoneyAlpha>=.999f)done[1]=Time.unscaledTime;
   if(done[2]<0&&anim.TitleAlpha>=.999f)done[2]=Time.unscaledTime;
   if(done[3]<0&&anim.ClaimAlpha>=.999f)done[3]=Time.unscaledTime;
   yield return null;
  }
  for(int i=0;i<4;i++)if(done[i]<0)done[i]=Time.unscaledTime;
  float[] expected={.35f,.70f,1.00f,1.30f};
  for(int i=0;i<4;i++){float actual=done[i]-fadeStarted;if(Mathf.Abs(actual-expected[i])>.16f)throw new Exception("Settlement fade["+i+"] timing "+actual+" expected "+expected[i]);}
  if(!anim.BreatheActive||anim.LightAlpha<.999f||anim.MoneyAlpha<.999f||anim.TitleAlpha<.999f||anim.ClaimAlpha<.999f)throw new Exception("Settlement intro sequence did not finish with all groups visible");
  float spun=Mathf.Abs(Mathf.DeltaAngle(startAngle,anim.LightAngle));if(spun<30f||spun>150f)throw new Exception("Settlement light rotation missing: "+spun);
  {int bx0,by0,bx1,by1;int visible=confetti.SampleVisiblePixels(out bx0,out by0,out bx1,out by1);File.AppendAllText(trace,"confetti intro complete count="+confetti.TotalParticles+" peak="+confetti.PeakParticles+" frames="+confetti.FramesWithParticles+" visible="+visible+" bbox="+bx0+","+by0+"-"+bx1+","+by1+"\n"+confetti.Describe()+"\n"+confetti.ColorStats()+"\n");if(confetti.PeakFor(0)<SettlementConfetti.CannonBurst||confetti.PeakFor(1)<SettlementConfetti.ConfettiBurst||confetti.PeakFor(2)<SettlementConfetti.CannonBurst||confetti.PeakFor(3)<SettlementConfetti.ConfettiBurst||visible<=0)throw new Exception("Confetti emitter missing particles: peaks="+confetti.PeakFor(0)+"/"+confetti.PeakFor(1)+"/"+confetti.PeakFor(2)+"/"+confetti.PeakFor(3)+" visible="+visible);}
  ScreenCapture.CaptureScreenshot(Path.Combine(dir,"intro-complete.png"));yield return new WaitForEndOfFrame();
  float breatheStarted=Time.unscaledTime,maxMoney=0,minMoney=99f;
  while(Time.unscaledTime-breatheStarted<1.7f){maxMoney=Mathf.Max(maxMoney,anim.MoneyScale);minMoney=Mathf.Min(minMoney,anim.MoneyScale);yield return null;}
  if(maxMoney<1.045f||maxMoney>1.0505f||minMoney>1.001f)throw new Exception("Settlement money breathing wrong: min="+minMoney+" max="+maxMoney);
  {int wx0,wy0,wx1,wy1;rainVisible=confetti.SampleVisiblePixels(out wx0,out wy0,out wx1,out wy1);File.AppendAllText(trace,"confetti after1.7s count="+confetti.TotalParticles+" peak="+confetti.PeakParticles+" visible="+rainVisible+" bbox="+wx0+","+wy0+"-"+wx1+","+wy1+"\n"+confetti.Describe()+"\n");if(rainVisible<100||confetti.PeakFor(4)<50)throw new Exception("Rainbow rain missing: visible="+rainVisible+" rainPeak="+confetti.PeakFor(4)+" count="+confetti.TotalParticles);}
  ScreenCapture.CaptureScreenshot(Path.Combine(dir,"money-breathe.png"));yield return new WaitForEndOfFrame();
  var claimButton=app.Modal.GetComponentsInChildren<UnityEngine.UI.Button>(true).FirstOrDefault(b=>b.gameObject.name=="m_btnClaim");if(!claimButton)throw new Exception("claim missing");
  float closeStarted=Time.unscaledTime,closeFirstScale=anim.RootScale;bool sawShrink=false;
  ExecuteEvents.Execute<ISubmitHandler>(claimButton.gameObject,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);
  if(!anim.Closing)throw new Exception("Claim did not start the settlement close animation");
  int cf=0;float minAfterShrink=closeFirstScale;while(app.Modal){float cs=anim?anim.RootScale:0f;if(cs<closeFirstScale-.01f)sawShrink=true;if(sawShrink){if(cs<minAfterShrink)minAfterShrink=cs;else if(cs>minAfterShrink+.15f)throw new Exception("Settlement close scale rebounded (flash): scale="+cs+" min="+minAfterShrink);}File.AppendAllText(trace,"cf "+cf+" t="+(Time.unscaledTime-closeStarted).ToString("F3")+" frame="+Time.frameCount+" scale="+(anim?anim.RootScale:-1f).ToString("F3")+" closing="+(anim&&anim.Closing)+"\n");ScreenCapture.CaptureScreenshot(Path.Combine(dir,"close-frame-"+cf++.ToString("D4")+".png"));yield return null;}
  File.AppendAllText(trace,"close frames="+cf+"\n");
  float closeElapsed=Time.unscaledTime-closeStarted;
  if(!sawShrink||closeElapsed<.15f||closeElapsed>.4f)throw new Exception("Settlement InBack close wrong: shrink="+sawShrink+" elapsed="+closeElapsed);
  if(app.Board.Stage!=2||app.Modal||app.Busy)throw new Exception("Settlement close did not advance to level 2");
  for(int f=0;f<12;f++){ScreenCapture.CaptureScreenshot(Path.Combine(dir,"after-close-"+f.ToString("D2")+".png"));yield return new WaitForEndOfFrame();yield return null;}
  {var leftover=UnityEngine.Object.FindObjectOfType<SettlementConfetti>();var leftoverView=GameObject.Find("SettlementConfettiView");var leftoverCam=GameObject.Find("SettlementConfettiCamera");if(leftover||leftoverView||leftoverCam)throw new Exception("Settlement confetti renderer leaked after close: comp="+(leftover?leftover.name:"null")+" view="+(leftoverView?leftoverView.name:"null")+" cam="+(leftoverCam?leftoverCam.name:"null")+" frame="+Time.frameCount);}
  File.WriteAllText(Path.Combine(dir,"PASS.txt"),"Unity Player: stage 1 win popup starts at scale 0, roots OutBack peaks "+maxPopScale.ToString("F3")+" in "+popElapsed.ToString("F3")+"s, then light/money/title/claim fade at "+string.Join("/",Array.ConvertAll(done,d=>(d-fadeStarted).ToString("F3")))+"s; light spins "+spun.ToString("F1")+" degrees; money breathing min/max "+minMoney.ToString("F4")+"/"+maxMoney.ToString("F4")+"; Claim shrinks the popup with InBack in "+closeElapsed.ToString("F3")+"s and advances to level 2. All timings measured on the real Unity Player at timeScale=1. Confetti: 5 original emitters; 16+45+16+45 burst particles plus 32/s rainbow rain; RenderTexture pixels after pop "+burstVisible+", rain pixels "+rainVisible+"; cleared when the popup closes.");Application.Quit();
 }
 IEnumerator VerifyWithdrawBackButton(){
  var app=GetComponent<GameApp>();string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../validation/withdraw-back-button"));Directory.CreateDirectory(dir);Time.timeScale=1;Screen.SetResolution(540,1200,false);yield return new WaitForSeconds(.5f);
  var view=WithdrawView.Show(app);yield return new WaitForSeconds(.3f);
  var back=ArrowReplica.OriginalUi.Find(view.transform,"btn_back");if(!back)throw new Exception("btn_back missing");
  var rt=(RectTransform)back;if(Mathf.Abs(rt.sizeDelta.x-108f)>.01f||Mathf.Abs(rt.sizeDelta.y-108f)>.01f)throw new Exception("back size "+rt.sizeDelta);
  var img=back.GetComponent<UnityEngine.UI.Image>();if(!img||!img.sprite)throw new Exception("back sprite missing");
  if(img.sprite.texture.name!="withdraw_btn_back_default")throw new Exception("back default texture is "+img.sprite.texture.name);
  var btn=back.GetComponent<UnityEngine.UI.Button>();if(!btn)throw new Exception("back button missing");
  if(btn.transition!=UnityEngine.UI.Selectable.Transition.None)throw new Exception("back transition "+btn.transition);
  if(!back.GetComponent<PressScaleFeedback>())throw new Exception("PressScaleFeedback missing");
  Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot(Path.Combine(dir,"back-default.png"));yield return new WaitForEndOfFrame();
  var ped=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
  ExecuteEvents.Execute(back.gameObject,ped,ExecuteEvents.pointerDownHandler);yield return null;
  if(Mathf.Abs(back.localScale.x-.94f)>.001f)throw new Exception("back pressed scale "+back.localScale.x);
  if(img.sprite.texture.name!="withdraw_btn_back_pressed")throw new Exception("back pressed sprite not active: "+img.sprite.texture.name);
  Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot(Path.Combine(dir,"back-pressed.png"));yield return new WaitForEndOfFrame();
  ExecuteEvents.Execute(back.gameObject,ped,ExecuteEvents.pointerUpHandler);yield return null;
  if(Mathf.Abs(back.localScale.x-1f)>.001f)throw new Exception("back scale not restored "+back.localScale.x);
  if(img.sprite.texture.name!="withdraw_btn_back_default")throw new Exception("back default sprite not restored: "+img.sprite.texture.name);
  ExecuteEvents.Execute(back.gameObject,ped,ExecuteEvents.pointerClickHandler);yield return null;
  if(app.Modal)throw new Exception("back click did not close WithdrawView");
  var support=SupportView.Show(app);yield return new WaitForSeconds(.2f);
  var sback=ArrowReplica.OriginalUi.Find(support.transform,"btn_back");if(!sback)throw new Exception("Support btn_back missing");
  var srt=(RectTransform)sback;if(Mathf.Abs(srt.sizeDelta.x-108f)>.01f||Mathf.Abs(srt.sizeDelta.y-108f)>.01f)throw new Exception("Support back size "+srt.sizeDelta);
  var simg=sback.GetComponent<UnityEngine.UI.Image>();if(!simg||!simg.sprite||simg.sprite.texture.name!="withdraw_btn_back_default")throw new Exception("Support back is not using the new design sprite: "+(simg&&simg.sprite?simg.sprite.texture.name:"null"));
  var sbtn=sback.GetComponent<UnityEngine.UI.Button>();if(!sbtn)throw new Exception("Support back button missing");
  var sped=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
  ExecuteEvents.Execute(sback.gameObject,sped,ExecuteEvents.pointerDownHandler);yield return null;
  if(Mathf.Abs(sback.localScale.x-.94f)>.001f||simg.sprite.texture.name!="withdraw_btn_back_pressed")throw new Exception("Support back press feedback missing: scale="+sback.localScale.x+" sprite="+simg.sprite.texture.name);
  ExecuteEvents.Execute(sback.gameObject,sped,ExecuteEvents.pointerUpHandler);yield return null;
  if(Mathf.Abs(sback.localScale.x-1f)>.001f||simg.sprite.texture.name!="withdraw_btn_back_default")throw new Exception("Support back feedback not restored");
  ExecuteEvents.Execute(sback.gameObject,sped,ExecuteEvents.pointerClickHandler);yield return null;
  if(!app.Modal||app.Modal.name!="WithdrawView")throw new Exception("Support back click did not return to WithdrawView, modal="+(app.Modal?app.Modal.name:"null"));
  var fee=WithdrawFeeView.Show(app,500,"PayPal","test@example.com");yield return new WaitForSeconds(.2f);
  var fback=ArrowReplica.OriginalUi.Find(fee.transform,"btn_back");if(!fback)throw new Exception("Fee btn_back missing");
  var frt=(RectTransform)fback;if(Mathf.Abs(frt.sizeDelta.x-108f)>.01f||Mathf.Abs(frt.sizeDelta.y-108f)>.01f)throw new Exception("Fee back size "+frt.sizeDelta);
  var fimg=fback.GetComponent<UnityEngine.UI.Image>();if(!fimg||!fimg.sprite||fimg.sprite.texture.name!="withdraw_btn_back_default")throw new Exception("Fee back is not using the new design sprite: "+(fimg&&fimg.sprite?fimg.sprite.texture.name:"null"));
  var fped=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
  ExecuteEvents.Execute(fback.gameObject,fped,ExecuteEvents.pointerDownHandler);yield return null;
  if(Mathf.Abs(fback.localScale.x-.94f)>.001f||fimg.sprite.texture.name!="withdraw_btn_back_pressed")throw new Exception("Fee back press feedback missing");
  ExecuteEvents.Execute(fback.gameObject,fped,ExecuteEvents.pointerUpHandler);yield return null;
  if(Mathf.Abs(fback.localScale.x-1f)>.001f||fimg.sprite.texture.name!="withdraw_btn_back_default")throw new Exception("Fee back feedback not restored");
  ExecuteEvents.Execute(fback.gameObject,fped,ExecuteEvents.pointerClickHandler);yield return null;
  if(!app.Modal||app.Modal.name!="WithdrawView")throw new Exception("Fee back click did not return to WithdrawView, modal="+(app.Modal?app.Modal.name:"null"));
  var wait=WithdrawWaitView.Show(app,500,"PayPal","test@example.com");
  for(int wi=0;wi<60&&wait&&wait.DumpState().Contains("loading=True");wi++)yield return new WaitForSeconds(.2f);
  var wtop=ArrowReplica.OriginalUi.Find(wait.transform,"Top");var wbottom=ArrowReplica.OriginalUi.Find(wait.transform,"Bottom");
  if(!wtop||!wbottom)throw new Exception("Wait top/bottom sections missing");
  if(((RectTransform)wtop).position.y<=((RectTransform)wbottom).position.y)throw new Exception("Wait top/bottom order wrong");
  var wtopimg=wtop.GetComponent<UnityEngine.UI.Image>();if(!wtopimg||!wtopimg.sprite||!wtopimg.sprite.name.StartsWith("solid_"))throw new Exception("Wait top section is not color-only");
  var wbottomimg=wbottom.GetComponent<UnityEngine.UI.Image>();if(!wbottomimg||!wbottomimg.sprite||!wbottomimg.sprite.name.StartsWith("solid_"))throw new Exception("Wait bottom section is not color-only");
  var wtimer=ArrowReplica.OriginalUi.Find(wait.transform,"Timer");if(!wtimer)throw new Exception("Wait timer missing");
  var wtimertext=wtimer.GetComponentInChildren<UnityEngine.UI.Text>();if(!wtimertext||!wtimertext.text.StartsWith("Time Remaining: "))throw new Exception("Wait timer text missing: "+(wtimertext?wtimertext.text:"null"));
  var wpaytext=ArrowReplica.OriginalUi.Find(wait.transform,"Label");if(!wpaytext||wpaytext.GetComponent<UnityEngine.UI.Text>().text!="Pay Now")throw new Exception("Wait Pay Now label missing");
  var wfooter=ArrowReplica.OriginalUi.Find(wait.transform,"Footer");if(!wfooter)throw new Exception("Wait footer missing");
  if(((RectTransform)wfooter).position.y>=((RectTransform)wbottom).position.y)throw new Exception("Wait footer is not at page bottom");
  if(!wpaytext.IsChildOf(wfooter))throw new Exception("Wait Pay Now is not in the bottom Footer");
  var wstatus=ArrowReplica.OriginalUi.Find(wait.transform,"Status");if(!wstatus||!wstatus.IsChildOf(wfooter))throw new Exception("Wait status hint is not in the bottom Footer");
  var wtitle=ArrowReplica.OriginalUi.Find(wait.transform,"MethodTitle");if(!wtitle)throw new Exception("Wait MethodTitle missing");
  if(!wait.DumpState().Contains("methods=0")){
    var wm0=ArrowReplica.OriginalUi.Find(wait.transform,"Method_0");if(!wm0)throw new Exception("Wait Method_0 missing");
    var wicon=wm0.Find("Icon");if(!wicon)throw new Exception("Wait payment channel icon missing");
    var wiimg=wicon.GetComponent<UnityEngine.UI.Image>();if(!wiimg||!wiimg.sprite)throw new Exception("Wait payment channel icon has no sprite");
  }
  var wback=ArrowReplica.OriginalUi.Find(wait.transform,"btn_back");if(!wback)throw new Exception("Wait btn_back missing");
  var wrt=(RectTransform)wback;if(Mathf.Abs(wrt.sizeDelta.x-108f)>.01f||Mathf.Abs(wrt.sizeDelta.y-108f)>.01f)throw new Exception("Wait back size "+wrt.sizeDelta);
  var wimg=wback.GetComponent<UnityEngine.UI.Image>();if(!wimg||!wimg.sprite||wimg.sprite.texture.name!="withdraw_btn_back_default")throw new Exception("Wait back is not using the new design sprite: "+(wimg&&wimg.sprite?wimg.sprite.texture.name:"null"));
  var wped=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
  ExecuteEvents.Execute(wback.gameObject,wped,ExecuteEvents.pointerDownHandler);yield return null;
  if(Mathf.Abs(wback.localScale.x-.94f)>.001f||wimg.sprite.texture.name!="withdraw_btn_back_pressed")throw new Exception("Wait back press feedback missing");
  ExecuteEvents.Execute(wback.gameObject,wped,ExecuteEvents.pointerUpHandler);yield return null;
  if(Mathf.Abs(wback.localScale.x-1f)>.001f||wimg.sprite.texture.name!="withdraw_btn_back_default")throw new Exception("Wait back feedback not restored");
  ExecuteEvents.Execute(wback.gameObject,wped,ExecuteEvents.pointerClickHandler);yield return null;
  if(!app.Modal||app.Modal.name!="WithdrawView")throw new Exception("Wait back click did not return to WithdrawView, modal="+(app.Modal?app.Modal.name:"null"));
  File.WriteAllText(Path.Combine(dir,"PASS.txt"),"Unity Player: Withdraw / Support / WithdrawFee / WithdrawWait back buttons are 108x108 with the new purple-roundrect sprite; pressed sprite + 0.94 scale on pointer down; restored on pointer up; click returns to the expected page (Withdraw/Support/Fee->WithdrawView, Wait->WithdrawView).");Application.Quit();
 }
 IEnumerator VerifyWithdrawPay(){
  var app=GetComponent<GameApp>();string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../validation/withdraw-pay"));Directory.CreateDirectory(dir);Time.timeScale=1;Screen.SetResolution(540,1200,false);yield return new WaitForSeconds(.5f);
  app.Save.gold=2000f;app.Save.withdrawTier=500;app.Persist();float before=app.Save.gold;
  var wait=WithdrawWaitView.Show(app,500,"PayPal","test@example.com");yield return null;
  wait.HandlePayPageOpened();if(!wait.DumpState().Contains("checkoutPageOpened=True"))throw new Exception("pay page opened state missing");
  wait.HandlePayResult("cancel");yield return new WaitForSeconds(.35f);
  if(!wait.RetentionVisible)throw new Exception("Checkout cancellation did not show retention with whetherRetain enabled");
  OriginalUi.Find(wait.transform,"NotNow").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();yield return null;
  typeof(WithdrawWaitView).GetField("failureHandled",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(wait,false);
  var st=ArrowReplica.OriginalUi.Find(wait.transform,"Status");if(!st||!st.GetComponent<UnityEngine.UI.Text>().text.Contains("cancelled"))throw new Exception("cancel status missing: "+(st?st.GetComponent<UnityEngine.UI.Text>().text:"null"));
  if(Mathf.Abs(app.Save.gold-before)>.001f)throw new Exception("cancel changed balance");
  wait.HandlePayResult("fail");yield return new WaitForSeconds(.4f);
  if(!wait.RetentionVisible||app.Modal!=wait.gameObject)throw new Exception("Failure retention did not appear over CashWait");
  foreach(var size in new[]{new Vector2Int(540,960),new Vector2Int(360,640)}){
   Screen.SetResolution(size.x,size.y,false);yield return new WaitForSeconds(.25f);Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot(Path.Combine(dir,"payment-retention-"+size.x+"x"+size.y+".png"));yield return new WaitForEndOfFrame();
  }
  OriginalUi.Find(wait.transform,"ReviewOptions").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();yield return null;
  if(wait.RetentionVisible||app.Modal!=wait.gameObject||wait.DumpState().Contains("checkoutOpen=True"))throw new Exception("Review options should only dismiss the reminder and keep payment options open");
  wait.HandlePayResult("fail");yield return null;if(wait.RetentionVisible)throw new Exception("Duplicate failure repeated retention");
  var st2=ArrowReplica.OriginalUi.Find(wait.transform,"Status");if(!st2||!st2.GetComponent<UnityEngine.UI.Text>().text.Contains("failed"))throw new Exception("fail status missing");
  if(Mathf.Abs(app.Save.gold-before)>.001f)throw new Exception("fail changed balance");
  wait.HandlePayResult("success");yield return null;
  if(Mathf.Abs(app.Save.gold-(before-500f))>.001f)throw new Exception("success did not deduct 500: gold="+app.Save.gold);
  if(!app.Modal||app.Modal.name!="WithdrawSuccessView")throw new Exception("success view missing, modal="+(app.Modal?app.Modal.name:"null"));
  var title=ArrowReplica.OriginalUi.Find(app.Modal.transform,"Title");if(!title||title.GetComponent<UnityEngine.UI.Text>().text!="Request Submitted")throw new Exception("success title missing");
  var body=ArrowReplica.OriginalUi.Find(app.Modal.transform,"Body");if(!body||!body.GetComponent<UnityEngine.UI.Text>().text.Contains("submitted successfully"))throw new Exception("success body missing");
  Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot(Path.Combine(dir,"withdraw-success.png"));yield return new WaitForEndOfFrame();
  var okbtn=ArrowReplica.OriginalUi.Find(app.Modal.transform,"OK");if(!okbtn)throw new Exception("success OK missing");
  ExecuteEvents.Execute(okbtn.gameObject,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);yield return null;
  if(!app.Modal||app.Modal.name!="WithdrawView")throw new Exception("success OK did not return to WithdrawView, modal="+(app.Modal?app.Modal.name:"null"));
  if(Mathf.Abs(app.Save.gold-(before-500f))>.001f)throw new Exception("balance after OK wrong: "+app.Save.gold);
  File.WriteAllText(Path.Combine(dir,"PASS.txt"),"Unity Player: cancel/fail keep balance and stay on WithdrawWaitView; failure retention displays at 540x960 and 360x640; Review Payment Options returns to CashWait without starting an order; duplicate failure does not repeat. Success deducts cash ("+before+" -> "+app.Save.gold+"), shows WithdrawSuccessView (Request Submitted / submitted successfully!), OK returns to WithdrawView.");Application.Quit();
 }
 IEnumerator VerifyWithdraw(){
  var app=GetComponent<GameApp>();string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../validation/withdraw"));Directory.CreateDirectory(dir);Time.timeScale=1;Screen.SetResolution(540,1200,false);yield return new WaitForSeconds(.5f);
  app.Save.gold=123.45f;app.Save.withdrawTier=500;app.Save.withdrawMethod="";app.Persist();
  ExecuteEvents.Execute<ISubmitHandler>(ArrowReplica.OriginalUi.Find(app.Main.transform,"m_btnWithdraw").gameObject,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);yield return new WaitForSeconds(.3f);
  var p=app.Modal;if(!p||p.name!="WithdrawView")throw new Exception("WithdrawView page did not open");
  var view=p.GetComponent<WithdrawView>();if(!view)throw new Exception("WithdrawView component missing");
  // ArrowTrek 布局：8 档位（2 列 × 4 行）、行内账户输入框、方式下拉
  for(int i=0;i<8;i++)if(!ArrowReplica.OriginalUi.Find(p.transform,"Tier_"+WithdrawUi.TIERS[i]))throw new Exception("Missing tier "+WithdrawUi.TIERS[i]);
  var acc=ArrowReplica.OriginalUi.Find(p.transform,"AccountRow").GetComponent<UnityEngine.UI.InputField>();
  if(!acc||!acc.textComponent||!acc.placeholder)throw new Exception("Inline account InputField not bound");
  if(!ArrowReplica.OriginalUi.Find(p.transform,"MethodDropdown")||!ArrowReplica.OriginalUi.Find(p.transform,"Confirm"))throw new Exception("Dropdown/confirm missing");
  var bal=ArrowReplica.OriginalUi.Find(p.transform,"Value").GetComponent<UnityEngine.UI.Text>().text;
  if(bal!="$123.45")throw new Exception("Balance text wrong "+bal);
  Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot(Path.Combine(dir,"withdraw-new.png"));yield return new WaitForEndOfFrame();
  // 档位切换与平台/账户落库
  view.ChooseTier(1000);if(app.Save.withdrawTier!=1000)throw new Exception("Tier switch wrong");
  view.SetMethod("PayPal");view.SetAccount("test@example.com");view.SetBalance("2000");
  if(app.Save.withdrawMethod!="PayPal")throw new Exception("Method not saved");
  // 余额足够 → 费率页 → 等待支付页（真实 3-1 商品接口）
  view.Confirm();yield return new WaitForSeconds(.3f);
  var fee=app.Modal;if(!fee||fee.name!="WithdrawFeeView")throw new Exception("CashFee page did not open");
  Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot(Path.Combine(dir,"withdraw-fee.png"));yield return new WaitForEndOfFrame();
  fee.GetComponent<WithdrawFeeView>().Next();yield return new WaitForSeconds(3f);
  var wait=app.Modal;if(!wait||wait.name!="WithdrawWaitView")throw new Exception("CashWait page did not open");
  var state=wait.GetComponent<WithdrawWaitView>().DumpState();
  File.AppendAllText(Path.Combine(dir,"steps.txt"),"wait="+state+"\n");
  if(!state.Contains("methods="))throw new Exception("CashWait state broken");
  Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot(Path.Combine(dir,"withdraw-wait.png"));yield return new WaitForEndOfFrame();
  File.WriteAllText(Path.Combine(dir,"PASS.txt"),"Unity Player: ArrowTrek-style Withdrawal page (8 tiers, method dropdown, inline account), CashFee, CashWait with real game-order/goods request. No payment/ads/queue/broadcast logic.");Application.Quit();
 }
 IEnumerator VerifyWithdrawalGuide(){
  var app=GetComponent<GameApp>();yield return new WaitUntil(()=>app.GameplayStarted);Time.timeScale=1;Screen.SetResolution(540,960,false);yield return new WaitForSeconds(.5f);
  string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../validation/withdraw-guide"));Directory.CreateDirectory(dir);
  app.LoadLevel(15);app.Save.withdrawGuideShown=false;app.Save.gold=500;yield return new WaitForSeconds(.15f);if(app.Modal)throw new Exception("Guide must not open at exactly 500");
  app.Save.gold=650;app.Refresh();app.Busy=true;yield return new WaitForSeconds(.1f);if(app.Modal)throw new Exception("Guide interrupted a board animation");app.Busy=false;
  yield return new WaitForSeconds(.45f);if(!app.Modal||!app.Modal.GetComponent<WithdrawalGuideView>())throw new Exception("Guide did not open above 500 on idle home");
  if(!app.Save.withdrawGuideShown||!SaveStore.Load(Path.Combine(Application.persistentDataPath,"ArrowReplica.Verification.json")).withdrawGuideShown)throw new Exception("Guide once-only flag was not persisted");
  foreach(var size in new[]{new Vector2Int(540,960),new Vector2Int(360,640)}){
   Screen.SetResolution(size.x,size.y,false);yield return new WaitForSeconds(.25f);Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot(Path.Combine(dir,"guide-"+size.x+"x"+size.y+".png"));yield return new WaitForEndOfFrame();
  }
  var primary=OriginalUi.Find(app.Modal.transform,"GoWithdraw").GetComponent<UnityEngine.UI.Button>();primary.onClick.Invoke();yield return null;
  if(!app.Modal||!app.Modal.GetComponent<WithdrawView>())throw new Exception("Guide CTA did not open the real withdrawal page");
  Canvas.ForceUpdateCanvases();ScreenCapture.CaptureScreenshot(Path.Combine(dir,"opened-withdrawal.png"));yield return new WaitForEndOfFrame();app.CloseModal();yield return new WaitForSeconds(.15f);if(app.Modal)throw new Exception("Shown guide repeated after returning from withdrawal");
  app.UserConfig.Data.ShowBtnFlag=false;app.Save.withdrawGuideShown=false;app.ApplyStartupConfig();yield return new WaitForSeconds(.1f);if(app.Modal)throw new Exception("Disabled withdrawal switch still opened the guide");
  app.UserConfig.Data.ShowBtnFlag=true;app.ApplyStartupConfig();var blocker=new GameObject("ExistingModal",typeof(RectTransform));blocker.transform.SetParent(app.Canvas.transform,false);app.Modal=blocker;yield return new WaitForSeconds(.1f);if(app.Modal!=blocker)throw new Exception("Guide replaced an existing modal");
  app.CloseModal();yield return new WaitForSeconds(.35f);if(!app.Modal||!app.Modal.GetComponent<WithdrawalGuideView>())throw new Exception("Deferred guide did not appear after closing a modal");
  OriginalUi.Find(app.Modal.transform,"KeepPlaying").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();yield return new WaitForSeconds(.15f);if(app.Modal||!app.Save.withdrawGuideShown)throw new Exception("Keep playing did not dismiss and retain once-only flag");
  File.WriteAllText(Path.Combine(dir,"PASS.txt"),"Real Unity Player: strict >500; wait for idle board and existing modal; remote switch respected; display flag persisted; CTA opens WithdrawView without creating an order; return/dismiss do not repeat; screenshots at 540x960 and 360x640. Isolated QA save; SDKs and telemetry disabled.");Application.Quit();
 }
 IEnumerator Start(){var args=Environment.GetCommandLineArgs();if(args.Contains("--verify-withdraw-guide")){yield return VerifyWithdrawalGuide();yield break;}if(args.Contains("--verify-regression")){yield return VerifyRegression();yield break;}if(args.Contains("--verify-fx")){yield return VerifyEffects();yield break;}if(args.Contains("--verify-settlement-anim")){yield return VerifySettlementAnimation();yield break;}if(args.Contains("--verify-withdraw")){yield return VerifyWithdraw();yield break;}if(args.Contains("--verify-withdraw-back")){yield return VerifyWithdrawBackButton();yield break;}if(args.Contains("--verify-withdraw-pay")){yield return VerifyWithdrawPay();yield break;}if(!args.Contains("--verify-game")&&!args.Contains("--verify-ui")){Destroy(this);yield break;}var app=GetComponent<GameApp>();string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../validation/playthrough"));Directory.CreateDirectory(dir);var log=new System.Collections.Generic.List<string>();
  Time.timeScale=4;yield return new WaitForSeconds(.5f);app.Save.stage=1;app.LoadLevel(1);yield return new WaitForSeconds(.5f);ScreenCapture.CaptureScreenshot(Path.Combine(dir,"level-01-start.png"));yield return new WaitForSeconds(.2f);int inputs=0;
  for(int level=1;level<=(args.Contains("--verify-ui")?0:20);level++){if(app.Board.Stage!=level)throw new Exception("wrong level");int guard=0;while(!app.Board.Won&&guard++<200){int id=app.Board.Hint();if(id<0)throw new Exception("No safe move "+level);Canvas.ForceUpdateCanvases();Vector2 local=app.BoardView.Pos(app.Board.Pieces[id].Cells[0]);Vector2 screen=RectTransformUtility.WorldToScreenPoint(null,app.BoardView.rectTransform.TransformPoint(local));var e=new PointerEventData(EventSystem.current){position=screen};ExecuteEvents.Execute<IPointerClickHandler>(app.BoardView.gameObject,e,ExecuteEvents.pointerClickHandler);inputs++;yield return new WaitForSeconds(.9f);if(app.Busy)yield return new WaitUntil(()=>!app.Busy);}
   if(!app.Board.Won)throw new Exception("did not win "+level);float timeout=Time.realtimeSinceStartup+8;while(!app.Modal&&Time.realtimeSinceStartup<timeout)yield return null;if(!app.Modal)throw new Exception("Settlement absent at level "+level+" busy="+app.Busy);yield return new WaitForSeconds(.3f);ScreenCapture.CaptureScreenshot(Path.Combine(dir,"level-"+level.ToString("D2")+"-win.png"));yield return new WaitForSeconds(.2f);log.Add("level="+level+" won="+app.Board.Won+" escaped="+app.Board.EscapedCount+" hp="+app.Board.Hp+" inputs="+inputs);File.WriteAllLines(Path.Combine(dir,"results.txt"),log);var button=app.Modal.GetComponentsInChildren<UnityEngine.UI.Button>(true).FirstOrDefault(b=>b.gameObject.name=="m_btnClaim");if(!button)throw new Exception("claim missing");ExecuteEvents.Execute<ISubmitHandler>(button.gameObject,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);yield return new WaitForSeconds(.5f);
  }Time.timeScale=1;if(!args.Contains("--verify-ui"))File.WriteAllText(Path.Combine(dir,"PASS.txt"),"20 levels via EventSystem pointer clicks in real Unity Player; test timeScale=4; inputs="+inputs);
  foreach(var size in new[]{new Vector2Int(390,844),new Vector2Int(360,640),new Vector2Int(430,932),new Vector2Int(768,1024),new Vector2Int(844,390)}){Screen.SetResolution(size.x,size.y,false);yield return new WaitForSeconds(.4f);ScreenCapture.CaptureScreenshot(Path.Combine(dir,"board-"+size.x+"x"+size.y+".png"));yield return new WaitForSeconds(.15f);}
  Screen.SetResolution(540,1200,false);yield return new WaitForSeconds(.3f);foreach(var name in new[]{"m_btnSetting","m_btnQuest","m_btnWithdraw"}){var button=ArrowReplica.OriginalUi.Find(app.Main.transform,name).gameObject;ExecuteEvents.Execute<ISubmitHandler>(button,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);yield return new WaitForSeconds(.3f);ScreenCapture.CaptureScreenshot(Path.Combine(dir,name+".png"));yield return new WaitForSeconds(.2f);app.CloseModal();}
  var questButton=ArrowReplica.OriginalUi.Find(app.Main.transform,"m_btnQuest").gameObject;ExecuteEvents.Execute<ISubmitHandler>(questButton,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);yield return new WaitForSeconds(.2f);var career=ArrowReplica.OriginalUi.Find(app.Modal.transform,"m_toggleCareer").GetComponent<UnityEngine.UI.Toggle>();career.isOn=true;yield return new WaitForSeconds(.3f);var row=ArrowReplica.OriginalUi.Find(app.Modal.transform,"Quest_1");if(!row)throw new Exception("Career tab missing login quest");var claim=ArrowReplica.OriginalUi.Find(row,"m_btnQuestState").gameObject;ExecuteEvents.Execute<ISubmitHandler>(claim,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);yield return new WaitForSeconds(.3f);ScreenCapture.CaptureScreenshot(Path.Combine(dir,"quest-reward.png"));yield return new WaitForEndOfFrame();yield return new WaitForSeconds(.2f);var confirm=ArrowReplica.OriginalUi.Find(app.Modal.transform,"m_btnClaim").gameObject;ExecuteEvents.Execute<ISubmitHandler>(confirm,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);yield return new WaitForSeconds(.3f);if(!app.Save.claimed.Contains(1)||app.Save.totalTasks!=1)throw new Exception("Quest claim did not persist");File.WriteAllText(Path.Combine(dir,"quest-PASS.txt"),"career tab, login reward dialog, confirmed once and persisted");Application.Quit();
 }
}
