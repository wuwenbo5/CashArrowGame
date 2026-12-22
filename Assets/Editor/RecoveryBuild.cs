using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using ArrowReplica;
public static class RecoveryBuild {
 public static void Prepare(){
  foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/Recovery/Textures"})){var path=AssetDatabase.GUIDToAssetPath(guid);var ti=(TextureImporter)AssetImporter.GetAtPath(path);if(ti.npotScale!=TextureImporterNPOTScale.None||ti.textureShape!=TextureImporterShape.Texture2D||ti.textureCompression!=TextureImporterCompression.Uncompressed||!ti.isReadable){ti.npotScale=TextureImporterNPOTScale.None;ti.textureShape=TextureImporterShape.Texture2D;ti.textureType=TextureImporterType.Default;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.isReadable=true;ti.mipmapEnabled=false;ti.maxTextureSize=4096;ti.SaveAndReimport();}}
  Directory.CreateDirectory("Assets/Scenes");var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var app=new GameObject("GameApp",typeof(GameApp));if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android&&EditorUserBuildSettings.activeBuildTarget!=BuildTarget.WebGL)app.AddComponent<LocalPlayVerification>();EditorSceneManager.SaveScene(scene,"Assets/Scenes/Main.unity");EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Main.unity",true)};
  PlayerSettings.companyName="Local Reconstruction";PlayerSettings.productName="Arrow Logic Replica";PlayerSettings.bundleVersion="1.0.15";PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"local.arrowlogic.replica");PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;PlayerSettings.defaultScreenWidth=540;PlayerSettings.defaultScreenHeight=1200;PlayerSettings.runInBackground=true;PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel24;PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)36;PlayerSettings.Android.bundleVersionCode=16;PlayerSettings.Android.useCustomKeystore=false;var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Recovery/Launcher.png");if(icon)PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown,new[]{icon});AssetDatabase.SaveAssets();
 }
 public static void Verify(){
  foreach(var path in Directory.GetFiles("Assets/Resources/Recovery/Textures","*.png")){var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(tex==null){AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);}if(tex==null)throw new Exception("AssetDatabase texture failed "+path);}
  var tests=new List<string>();Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception("FAILED "+name);tests.Add(name);};
  ApiEnvironmentVerification.Run(check);
  CountryConfigVerification.Run(check);
  UserConfigVerification.Run(check);
  AnalyticsVerification.Run(check);
  UiTrackingVerification.Run(check);
  WithdrawalGuideVerification.Run(check);
  NetworkLogVerification.Run(check);
  ApiCredentialsVerification.Run(check);
  ApiErrorVerification.Run(check);
  PaymentRetentionVerification.Run(check);
  check(Board.ResourceId(101)==5&&Board.ResourceId(196)==100&&Board.ResourceId(197)==5,"loop boundaries");
  var totals=new List<string>();for(int n=1;n<=100;n++){var level=JsonUtility.FromJson<Level>(Resources.Load<TextAsset>("Recovery/Levels/Level_"+n).text);var b=new Board(level,n);int guard=0;while(!b.Won&&guard++<200){int id=b.Hint();if(id<0)break;var move=b.Click(id);check(move!=null&&move.Kind==MoveKind.Escaped,"level "+n+" safe escape "+id);}if(n==93)check(b.EscapedCount==108&&b.Pieces.Where(p=>!p.Escaped).Select(p=>p.Id).SequenceEqual(new[]{9,23,26,29,46,51,55,61}),"93 original obstruction");else check(b.Won,"level "+n+" content model clear");totals.Add(n+":"+b.EscapedCount+"/"+b.Pieces.Count);}
  var l15=JsonUtility.FromJson<Level>(Resources.Load<TextAsset>("Recovery/Levels/Level_15").text);var board=new Board(l15,15);check(board.Click(5).Kind==MoveKind.Collision&&board.Hp==2,"collision charges once");check(board.Click(5).Kind==MoveKind.Collision&&board.Hp==2,"repeat collision no charge");check(board.Undo()&&board.Hp==2,"undo noncost collision");check(board.Undo()&&board.Hp==3,"undo cost collision restores hp");board.Click(5);check(board.Hp==3,"undo preserves collision-cost set");
  var one=new Board(l15,1);one.Click(5);check(one.Hp==3,"stage one collision exemption");var ids=board.Pieces[5].Cells.ToArray();board.Click(5);check(board.Pieces[5].Cells.SequenceEqual(ids),"collision rollback");
  var dotLevel=new Level{GridXSize=5,GridYSize=5,Arrows=new[]{new ArrowConfig{Indices=new[]{12,11,6,1}}}};
  var dotBoard=new Board(dotLevel,2);var dotBefore=dotBoard.Pieces[0].Cells.ToArray();var dotTrail=CellDotTrail.Build(dotBoard,0,dotBefore);
  check(dotTrail.Select(d=>d.Cell).SequenceEqual(new[]{1,6,11,12,13,14}),"leave dots follow vacated bent path and in-board exit corridor only");
  check(dotTrail.Select(d=>d.Step).SequenceEqual(new[]{0,1,2,3,4,5}),"leave dots are scheduled at discrete grid steps");
  check(dotBoard.Pieces[0].Cells.SequenceEqual(dotBefore)&&!dotBoard.Pieces[0].Escaped,"building dot trail does not mutate gameplay");
  dotBoard.Click(0);check(CellDotTrail.Build(dotBoard,0,dotBefore).Select(d=>d.Cell).SequenceEqual(dotTrail.Select(d=>d.Cell)),"dot trail remains available after escaped piece cells are cleared");
  var blockedDotBoard=new Board(new Level{GridXSize=5,GridYSize=5,Arrows=new[]{new ArrowConfig{Indices=new[]{12,11,6,1}},new ArrowConfig{Indices=new[]{13}}}},2);
  check(CellDotTrail.Build(blockedDotBoard,0,blockedDotBoard.Pieces[0].Cells).Count==0,"collision and retract paths leave no permanent dots");
  var edgeDotBoard=new Board(new Level{GridXSize=3,GridYSize=1,Arrows=new[]{new ArrowConfig{Indices=new[]{2,1,0}}}},2);
  check(CellDotTrail.Build(edgeDotBoard,0,edgeDotBoard.Pieces[0].Cells).Select(d=>d.Cell).SequenceEqual(new[]{0,1,2}),"off-board virtual cells do not create dots");
  check(Math.Abs(BoardDotGraphic.Scale(0)-.25f)<.0001f&&Math.Abs(BoardDotGraphic.Scale(.18f)-1.15f)<.0001f&&Math.Abs(BoardDotGraphic.Scale(.26f)-.7f)<.0001f,"original leave circle scale endpoints");
  check(BoardDotGraphic.Fade(0)==0&&Math.Abs(BoardDotGraphic.Fade(.14f)-.65f)<.0001f&&Math.Abs(BoardDotGraphic.Fade(30)-.65f)<.0001f,"original leave circle fades in and stays visible");
  check(Resources.Load<Texture2D>("Recovery/Textures/sharedassets1.assets_5").width==32,"original 32 pixel Circle texture retained");
  var dotTestRoot=new GameObject("DotVerification",typeof(RectTransform));var testLines=new GameObject("Lines",typeof(RectTransform),typeof(CanvasRenderer),typeof(BoardGraphic)).GetComponent<BoardGraphic>();testLines.transform.SetParent(dotTestRoot.transform,false);testLines.Board=dotBoard;testLines.rectTransform.sizeDelta=new Vector2(500,500);
  var testDots=new GameObject("Dots",typeof(RectTransform),typeof(CanvasRenderer),typeof(BoardDotGraphic)).GetComponent<BoardDotGraphic>();testDots.transform.SetParent(dotTestRoot.transform,false);testDots.BoardView=testLines;testLines.Dots=testDots;
  testDots.BeginEscape(dotBoard,0,dotBefore);check(testDots.PersistentCount==1,"only first vacated grid cell appears when a move starts");testDots.AdvanceEscape(2);check(testDots.PersistentCount==3,"leave dots reveal as tail crosses grid steps");testDots.FinishEscape();check(testDots.PersistentCount==6,"all in-board leave dots survive completed escape");testDots.AdvanceEscape(100);check(testDots.PersistentCount==6,"render refresh does not duplicate completed trail");
  var anchor=testLines.Pos(12);testLines.Zoom=2;testLines.Pan=new Vector2(15,-9);check(Vector2.Distance(testLines.Pos(12),anchor*2+testLines.Pan)<.001f&&testDots.PersistentCount==6,"dots use board zoom and pan coordinates");testDots.Clear();check(testDots.PersistentCount==0,"new board clears all persistent dots and pending emissions");UnityEngine.Object.DestroyImmediate(dotTestRoot);
  check(SettlementAnimation.OutBack(0)==0&&Mathf.Abs(SettlementAnimation.OutBack(1)-1)<.0001f&&SettlementAnimation.OutBack(.6f)>1,"settlement pop OutBack overshoots");
  check(SettlementAnimation.InBack(0)==0&&Mathf.Abs(SettlementAnimation.InBack(1)-1)<.0001f&&SettlementAnimation.InBack(.2f)<0,"settlement close InBack anticipates");
  check(SettlementAnimation.OutQuad(0)==0&&Mathf.Abs(SettlementAnimation.OutQuad(.5f)-.75f)<.0001f&&SettlementAnimation.OutQuad(1)==1,"settlement fade OutQuad");
  check(Mathf.Abs(SettlementAnimation.InOutSine(0))<.0001f&&Mathf.Abs(SettlementAnimation.InOutSine(.5f)-.5f)<.0001f&&Mathf.Abs(SettlementAnimation.InOutSine(1)-1)<.0001f,"settlement breathe InOutSine");
  check(Mathf.Abs(SettlementAnimation.PopDuration-.2f)<.00001f&&Mathf.Abs(SettlementAnimation.LightFadeDuration-.35f)<.00001f&&Mathf.Abs(SettlementAnimation.MoneyFadeDuration-.35f)<.00001f&&Mathf.Abs(SettlementAnimation.TitleFadeDuration-.30f)<.00001f&&Mathf.Abs(SettlementAnimation.ClaimFadeDuration-.30f)<.00001f,"settlement fade durations from original");
  check(SettlementAnimation.LightSpinDuration==6f&&SettlementAnimation.LightSpinDegrees==-360f&&Mathf.Abs(SettlementAnimation.BreathDuration-.8f)<.00001f&&Mathf.Abs(SettlementAnimation.BreathScale-1.05f)<.00001f&&Mathf.Abs(SettlementAnimation.CloseDuration-.2f)<.00001f,"settlement spin/breath/close constants from original");
  var settlementUi=new OriginalUi();var settlementParent=new GameObject("SettlementAnimationVerification");var settlementPanel=settlementUi.Build("uigamesettlement",settlementParent.transform);var settlementAnim=settlementPanel.AddComponent<SettlementAnimation>();settlementAnim.Initialize(settlementPanel);
  check(settlementAnim.RootScale==0f&&settlementAnim.LightAlpha==0f&&settlementAnim.MoneyAlpha==0f&&settlementAnim.TitleAlpha==0f&&settlementAnim.ClaimAlpha==0f,"settlement intro visuals start transparent at scale zero");
  check(settlementPanel.GetComponentsInChildren<CanvasGroup>(true).Length==4&&settlementPanel.transform.Find("m_imgLight")!=null&&settlementPanel.transform.Find("m_tfMoney")!=null&&settlementPanel.transform.Find("m_goTittle")!=null&&settlementPanel.transform.Find("m_btnClaim")!=null,"settlement four original animation groups found");
  var pWin=OriginalUi.Find(settlementPanel.transform,"m_goWinParticle");check(pWin!=null&&OriginalUi.Find(pWin,"ParticleConffeti")&&OriginalUi.Find(pWin,"ParticleConffeti (1)")&&OriginalUi.Find(pWin,"ConfettiBlastRainbow"),"settlement original confetti root nodes found");
  var pRainbow=SettlementConfetti.Rainbow();check(pRainbow.colorKeys.Length==5&&pRainbow.alphaKeys.Length==2&&pRainbow.colorKeys[0].color==Color.white&&Mathf.Abs(pRainbow.colorKeys[1].time-.26509874f)<.0001f&&Mathf.Abs(pRainbow.alphaKeys[0].alpha-1f)<.0001f,"confetti original rainbow start-colour gradient");
  check(SettlementConfetti.EmitterCount==5&&SettlementConfetti.CannonBurst==16&&SettlementConfetti.ConfettiBurst==45&&SettlementConfetti.RainRate==32f&&SettlementConfetti.LeftScale==100f&&SettlementConfetti.RainScale==80f,"confetti original emitter counts/scales");
  UnityEngine.Object.DestroyImmediate(settlementParent);
  var qs=JsonUtility.FromJson<QuestTable>(Resources.Load<TextAsset>("Recovery/Data/ArrowQuestConfig").text).rows;var bonusConfig=JsonUtility.FromJson<BonusTable>(Resources.Load<TextAsset>("Recovery/Data/ArrowLevelBouns").text);var bs=bonusConfig.rows;
  var moneyConfig=JsonUtility.FromJson<MoneyTable>(Resources.Load<TextAsset>("Recovery/Data/ArrowMoney").text).rows;
  float settlementTotal=0,playthroughBalance=0;var rewardResults=new List<string>{"stage,settlement,cumulative_settlement,balance_without_quests"};
  for(int stage=1;stage<=8;stage++){
   float amount=Economy.Bonus(stage,bonusConfig);check(amount>0,"positive stage reward "+stage);if(stage>1)check(amount<Economy.Bonus(stage-1,bonusConfig),"stage reward decreases through eight "+stage);
   if(stage>=3)check(Math.Abs((Economy.Bonus(stage-1,bonusConfig)-amount)-(Economy.Bonus(1,bonusConfig)-Economy.Bonus(2,bonusConfig)))<.001f,"stage reward decreases by equal amounts through eight "+stage);
   settlementTotal+=amount;var level=JsonUtility.FromJson<Level>(Resources.Load<TextAsset>("Recovery/Levels/Level_"+stage).text);var playBoard=new Board(level,stage);int guard=0;
   while(!playBoard.Won&&guard++<200){int id=playBoard.Hint();if(id<0)break;var move=playBoard.Click(id);if(move!=null&&move.Kind==MoveKind.Escaped)playthroughBalance+=Economy.ArrowMoney(stage,moneyConfig);}
   check(playBoard.Won,"reward playthrough clears level "+stage);playthroughBalance+=amount;
   if(stage==4)check(playthroughBalance<500,"fresh save remains below 500 through four without quests");
   if(stage==5){check(settlementTotal>500,"five settlements alone exceed 500");check(playthroughBalance>500,"fresh save playthrough exceeds 500 at five without quests");}
   rewardResults.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,"{0},{1:F2},{2:F2},{3:F2}",stage,amount,settlementTotal,playthroughBalance));
  }
  foreach(int stage in new[]{8,9,24,25,100,101,197,10000,int.MaxValue})check(Economy.Bonus(stage,bonusConfig)==5,"fixed five reward from eight including looped stage "+stage);
  check(Economy.Bonus(1,new BonusTable{stageRewards=new[]{9f,3f}})==9&&Economy.Bonus(200,new BonusTable{stageRewards=new[]{9f,3f}})==3,"stage reward values and repetition come from configuration");
  File.WriteAllText("validation/stage-reward-results.csv",string.Join("\n",rewardResults)+"\n");
  var save=new SaveData{stage=2,passes=20,dailyPasses=3,gold=250,day="2026-11-29",claimed=new List<int>{2,11}};
  check(Economy.QuestProgress(qs.First(q=>q.ID==11),save)==3&&Economy.QuestProgress(qs.First(q=>q.ID==6),save)==20,"daily and career counts separated");
  check(Economy.RefreshDay(save,"2026-11-30",qs)&&save.dailyPasses==0&&save.claimed.Contains(2)&&!save.claimed.Contains(11),"day reset retains career claims");check(!Economy.RefreshDay(save,"2026-11-30",qs),"same date no double reset");
  var daily=qs.First(q=>q.ID==11);check(!Economy.ClaimQuest(daily,save,bs,out _),"incomplete quest cannot claim");save.dailyPasses=1;float beforeQuest=save.gold;check(Economy.ClaimQuest(daily,save,bs,out float reward)&&Math.Abs(reward-75f)<.001f&&Math.Abs(save.gold-beforeQuest-75f)<.001f,"quest reward by balance multiplier increased fifty times and credited");check(!Economy.ClaimQuest(daily,save,bs,out _),"quest duplicate claim rejected");save.gold=400;check(Math.Abs(Economy.QuestBonus(daily,save,bs)-60f)<.001f,"fixed quest bonus boundary increased fifty times");save.gold=4999.9995f;check(Economy.QuestBonus(daily,save,bs)==0,"zero reward final balance range");
  foreach(var q in qs.Where(q=>q.QuestType!=2))check(Math.Abs(Economy.QuestBonus(q,new SaveData{stage=1},bs)-75f)<.001f,"first stage quest reward increased fifty times "+q.ID);
  var broadcastTables=JsonUtility.FromJson<BroadcastTables>(Resources.Load<TextAsset>("Recovery/Data/tables").text);
  check(broadcastTables.RandomNames.rows.Length==430&&broadcastTables.RandomNames.rows.Distinct().Count()==360,"original broadcast name pool retains all 430 rows and duplicate weighting");
  check(BroadcastRules.Amounts.SequenceEqual(new[]{500,1000,2500}),"home broadcast uses original amount pool");
  check(BroadcastRules.MaskName(null)=="Pla***r"&&BroadcastRules.MaskName(" \t")=="Pla***r","broadcast missing names use masked Player fallback");
  check(BroadcastRules.MaskName("A")=="A***"&&BroadcastRules.MaskName("Al")=="Al***","broadcast masks one and two character names");
  check(BroadcastRules.MaskName("Ada")=="A***a"&&BroadcastRules.MaskName("Adair")=="A***r","broadcast masks three through five character names");
  check(BroadcastRules.MaskName("Player")=="Pla***r"&&BroadcastRules.MaskName("Hawthorne")=="Haw***e"&&BroadcastRules.MaskName(" Adair \t")=="A***r","broadcast long names and trimming follow original rule");
  check(BroadcastRules.PickName(new[]{" ",null},new System.Random(1))=="Pla***r"&&BroadcastRules.PickName(new[]{"Adair"},new System.Random(1))=="A***r","broadcast name selection tolerates invalid rows");
  string broadcastTemplate=BroadcastRules.Localized(broadcastTables,"commonText_Withdraw","English"),currencyTemplate=BroadcastRules.Localized(broadcastTables,"common_CurrencyFormat","English");
  check(BroadcastRules.Message("A***r",1000,broadcastTemplate,currencyTemplate)=="Congratulations A***r on successfully withdrawing <color=#ff0000>$1000.00!</color>","broadcast uses original localized template currency precision and red amount");
  var broadcastClock=new BroadcastClock();check(broadcastClock.Advance(10)==0&&broadcastClock.Offset(50)==0,"home broadcast holds still for ten seconds");
  check(broadcastClock.Advance(.175)==0&&Math.Abs(broadcastClock.Offset(50)-12.5f)<.001f,"home broadcast exits upward with InQuad easing");
  check(broadcastClock.Advance(.175)==1&&Math.Abs(broadcastClock.Offset(50)+50)<.001f,"home broadcast swaps once offscreen and restarts below");
  check(broadcastClock.Advance(.35)==0&&Math.Abs(broadcastClock.Offset(50))<.001f,"home broadcast returns to original position in .35 seconds");
  check(broadcastClock.Advance(BroadcastClock.CycleSeconds*2)==2,"home broadcast continues through repeated complete cycles");
  broadcastClock.Reset();check(broadcastClock.Elapsed==0&&broadcastClock.Offset(50)==0,"home broadcast reset does not retain an earlier offset");
  var combo=new ComboState();check(combo.Escape(0)==-1&&combo.Escape(5)==-1&&combo.Escape(10)==0,"safe combo inclusive five second boundary");check(combo.Escape(15.01f)==-1,"safe combo timeout");check(Math.Abs(combo.Reward(0)-1)<.0001f&&combo.Reward(2)>1,"reward combo inclusive two seconds");check(Math.Abs(combo.Reward(4.01f)-1)<.0001f,"reward combo timeout");
  combo.Reset();for(int n=0;n<36;n++){float actual=combo.Reward(n*.1f);float expected=(float)Math.Pow(1.0594631433486938,Math.Min(12,2*(n/5)+.2*(n%5)));check(Math.Abs(actual-expected)<.00001f,"reward pitch native step "+n);}combo.ResetReward();check(Math.Abs(combo.Reward(3.6f)-1)<.00001f,"collision resets reward pitch");check(Math.Abs(combo.Reward(5.6f)-Math.Pow(1.0594631433486938,.2))<.00001f,"reward exact two second boundary");check(Math.Abs(combo.Reward(7.601f)-1)<.00001f,"reward timeout resets pitch");
  string testPath=Path.GetFullPath("validation/test-player.json");SaveStore.Write(testPath,new SaveData{stage=7,gold=250});SaveStore.Write(testPath,new SaveData{stage=8,gold=251});File.WriteAllText(testPath,"broken");check(SaveStore.Load(testPath).stage==7,"corrupt primary recovers backup");check(SaveStore.Load(testPath+".missing").stage==1,"missing save clean start");
  var ui=new OriginalUi();var parent=new GameObject("UiVerification");foreach(var p in ui.Data.panels){var obj=ui.Build(p.name,parent.transform);check(obj!=null&&obj.GetComponentsInChildren<RectTransform>(true).Length==p.nodes.Length,"UI nodes "+p.name);UnityEngine.Object.DestroyImmediate(obj);}UnityEngine.Object.DestroyImmediate(parent);foreach(var s in ui.Data.sprites)check(ui.Sprite(s.id)!=null,"sprite "+s.id+" "+s.name+" texture="+s.texture);check(Resources.Load<Font>("Recovery/OriginalFont")!=null,"original font");
  var broadcastParent=new GameObject("BroadcastVerification");var broadcastMain=ui.Build("uiarrowescapegamepanel",broadcastParent.transform);var ticker=broadcastMain.AddComponent<MainBroadcast>();ticker.Initialize(broadcastMain,"English");
  var broadcastText=OriginalUi.Find(broadcastMain.transform,"m_textBroadcastText").GetComponent<UnityEngine.UI.Text>();
  check(ticker.MessageCount==1&&broadcastText.text.StartsWith("Congratulations ")&&!broadcastText.text.Contains("{0}")&&broadcastText.supportRichText,"home broadcast starts with a populated message immediately");
  check(Enumerable.Range(1,4).Count(i=>OriginalUi.Find(broadcastText.transform,"m_imgT"+i).gameObject.activeSelf)==1,"home broadcast shows exactly one original avatar");
  check(broadcastText.transform.parent.GetComponent<UnityEngine.UI.RectMask2D>()!=null&&!broadcastText.raycastTarget&&broadcastText.fontSize>=20&&broadcastText.fontSize<=30,"home broadcast is clipped fitted to one line and does not intercept gameplay");
  UnityEngine.Object.DestroyImmediate(broadcastParent);
  check(PrivacyConsent.ShouldPrompt(false,false)&&!PrivacyConsent.ShouldPrompt(true,false),"privacy prompt appears only before consent has been recorded");
  check(!PrivacyConsent.ShouldPrompt(false,true),"isolated gameplay verification bypasses prompt without recording user consent");
  var pendingPrivacyApp=new GameObject("PendingPrivacyVerification",typeof(GameApp)).GetComponent<GameApp>();pendingPrivacyApp.Save=new SaveData();pendingPrivacyApp.SendMessage("OnApplicationPause",false);check(!pendingPrivacyApp.GameplayStarted&&pendingPrivacyApp.Main==null&&pendingPrivacyApp.Board==null,"serialized SaveData does not mark gameplay started or access audio while privacy prompt is pending");UnityEngine.Object.DestroyImmediate(pendingPrivacyApp.gameObject);
  var privacyConfig=JsonUtility.FromJson<PrivacyPromptConfig>(Resources.Load<TextAsset>("Recovery/Data/PrivacyPrompt").text);
  check((privacyConfig.prefix+privacyConfig.linkText+" "+privacyConfig.suffix.Replace("\n"," "))=="Please review our \"Privacy Policy\" before playing. Tap \"Continue\" to accept and start.","privacy prompt retains original body wording");
  check(privacyConfig.privacyPolicyUrl=="https://sites.google.com/view/arrowcashwithdrawgame"&&PrivacyConsent.IsValidPolicyUrl(privacyConfig.privacyPolicyUrl),"privacy link retains original configured policy URL");
  check(!PrivacyConsent.IsValidPolicyUrl("")&&!PrivacyConsent.IsValidPolicyUrl("file:///tmp/policy")&&!PrivacyConsent.IsValidPolicyUrl("https://"),"privacy link validation requires an absolute web URL");
  var privacyParent=new GameObject("PrivacyVerification");int testContinues=0;var privacyUi=PrivacyPrompt.Show(privacyParent.transform,ui,privacyConfig,()=>testContinues++);
  check(privacyUi.GetComponentsInChildren<Button>(true).Length==2&&testContinues==0,"privacy dialog offers only policy link and Continue and starts without accepting");
  check(OriginalUi.Find(privacyUi.transform,"PrivacyDialog").GetComponent<RectTransform>().sizeDelta==new Vector2(930,410),"privacy dialog matches original native dialog proportions");
  check(OriginalUi.Find(privacyUi.transform,"m_textProgress").GetComponent<Text>().text=="0%"&&OriginalUi.Find(privacyUi.transform,"m_imgProgressBar").GetComponent<Image>().fillAmount==0,"privacy gate waits over original zero-percent loading panel");
  check(OriginalUi.Find(privacyUi.transform,"PrivacyPolicyLink").GetComponent<Text>().color==Color.blue&&OriginalUi.Find(privacyUi.transform,"Underline")!=null,"privacy policy is a blue underlined clickable link");
  check(OriginalUi.Find(privacyUi.transform,"Image").GetComponent<LaunchGradient>()!=null,"privacy gate restores original purple launch gradient");
  var consentClick=OriginalUi.Find(privacyUi.transform,"PrivacyContinue").GetComponent<Button>().onClick;consentClick.Invoke();consentClick.Invoke();check(testContinues==1,"privacy Continue callback is delivered once using an isolated test callback");UnityEngine.Object.DestroyImmediate(privacyParent);
  var tutorialParent=new GameObject("TutorialVerification",typeof(RectTransform));var tutorialGameplay=new GameObject("ExistingGameplay");tutorialGameplay.transform.SetParent(tutorialParent.transform,false);var tutorial=FirstLevelTutorial.Create(ui,tutorialParent.transform);
  check(tutorial.transform.GetSiblingIndex()==tutorialParent.transform.childCount-1,"tutorial renders above the existing full screen gameplay background");
  check(!tutorial.gameObject.activeSelf,"tutorial waits for a level after the privacy gate");tutorial.EnterLevel(1);
  check(tutorial.HandVisible&&tutorial.gameObject.activeSelf,"level one displays the tutorial hand and banner");
  var tutorialHand=tutorial.GetComponentInChildren<TutorialHandGraphic>(true);var tutorialText=tutorial.GetComponentInChildren<Text>(true);var tutorialBanner=OriginalUi.Find(tutorial.transform,"Image").GetComponent<RectTransform>();
  check(tutorialText.text=="Tap to clear arrows"&&tutorialText.font==ui.Font&&tutorialText.fontSize==70,"tutorial uses the original wording and font");
  check(tutorialBanner.anchoredPosition==new Vector2(0,390)&&tutorialBanner.sizeDelta==new Vector2(732,185),"tutorial banner retains original bottom anchor and dimensions");
  check(tutorial.GetComponentsInChildren<Graphic>(true).All(g=>!g.raycastTarget),"tutorial hand and banner never intercept game controls");
  check(tutorialHand.Data.animation=="guide3"&&tutorialHand.Data.loop&&tutorialHand.Data.duration==2&&tutorialHand.Data.mesh.vertices.Length==36&&tutorialHand.Data.mesh.triangles.Length==48,"tutorial recovers the original two second guide3 deforming mesh");
  check(tutorialHand.mainTexture.width==252&&tutorialHand.mainTexture.height==183,"tutorial texture restores the trimmed atlas logical size");
  check(Vector2.Distance(tutorialHand.VertexAt(0,0),tutorialHand.VertexAt(0,1))>30&&Vector2.Distance(tutorialHand.VertexAt(0,0),tutorialHand.VertexAt(0,2))<.001f,"tutorial hand moves through the keyframes and loops without a jump");
  var tutorialBoardGo=new GameObject("TutorialBoard",typeof(RectTransform),typeof(CanvasRenderer),typeof(BoardGraphic));var tutorialBoard=tutorialBoardGo.GetComponent<BoardGraphic>();tutorialBoard.rectTransform.sizeDelta=new Vector2(960,1110);tutorialBoard.Board=new Board(JsonUtility.FromJson<Level>(Resources.Load<TextAsset>("Recovery/Levels/Level_1").text),1);int downCount=0,clickCount=0;
  tutorialBoard.ArrowPointerDown=id=>{downCount++;tutorial.ArrowPressed();};tutorialBoard.Click=id=>{clickCount++;tutorialBoard.Board.Click(id);};
  var tutorialPointer=new PointerEventData(null){button=PointerEventData.InputButton.Left,position=new Vector2(470,540)};tutorialBoard.OnPointerDown(tutorialPointer);
  check(tutorial.HandVisible&&downCount==0,"blank pointer down preserves the tutorial hand");
  tutorialPointer.position=tutorialBoard.rectTransform.TransformPoint(tutorialBoard.Pos(tutorialBoard.Board.Pieces[0].Cells[1]));tutorialBoard.OnPointerDown(tutorialPointer);
  check(!tutorial.HandVisible&&downCount==1&&clickCount==0&&tutorialBoard.Board.EscapedCount==0,"arrow pointer down hides only the hand before the arrow click");
  check(tutorialText.gameObject.activeInHierarchy&&tutorialBanner.gameObject.activeInHierarchy,"first arrow press retains the tutorial text and banner");
  tutorialBoard.OnPointerClick(tutorialPointer);check(clickCount==1&&tutorialBoard.Board.EscapedCount==1,"tutorial pointer down preserves normal click to clear an arrow");
  tutorial.EnterLevel(1);check(tutorial.HandVisible,"reentering level one resets the original tutorial hand");
  tutorial.EnterLevel(2);check(!tutorial.gameObject.activeSelf&&!tutorial.HandVisible,"level two hides the entire first level tutorial");
  tutorial.EnterLevel(101);check(!tutorial.gameObject.activeSelf,"later looped levels do not revive the first level tutorial");
  UnityEngine.Object.DestroyImmediate(tutorialBoardGo);UnityEngine.Object.DestroyImmediate(tutorialParent);
  var wavs=Directory.GetFiles("Assets/Resources/Recovery/Audio","*.wav");check(wavs.Length==17,"17 decoded original audio clips");foreach(var wav in wavs)check(AssetDatabase.LoadAssetAtPath<AudioClip>(wav)!=null,"audio imports "+Path.GetFileName(wav));
  File.WriteAllText("validation/core-tests.txt",string.Join("\n",tests)+"\nLEVELS\n"+string.Join("\n",totals));Debug.Log("RECOVERY_VERIFY_PASS "+tests.Count);
 }
 public static void BuildMac(){Prepare();Verify();Directory.CreateDirectory("builds");var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Main.unity"},locationPathName="builds/ArrowLogic.app",target=BuildTarget.StandaloneOSX,options=BuildOptions.Development});if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed");}
 public static void BuildWebGL(){
  Prepare();Verify();
  PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Disabled;
  PlayerSettings.WebGL.template="PROJECT:ArrowPortrait";
  PlayerSettings.WebGL.initialMemorySize=128;
  PlayerSettings.SetScriptingBackend(BuildTargetGroup.WebGL,ScriptingImplementation.IL2CPP);
  Directory.CreateDirectory("builds/WebGL");
  var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Main.unity"},locationPathName="builds/WebGL",target=BuildTarget.WebGL,options=BuildOptions.Development});
  File.WriteAllText("validation/webgl-build-summary.json",JsonUtility.ToJson(new BuildSummary{result=report.summary.result.ToString(),bytes=(long)report.summary.totalSize,errors=report.summary.totalErrors,warnings=report.summary.totalWarnings,engine=Application.unityVersion},true));
  if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("WebGL build failed");
 }
 public static void ExportAndroidForAnalytics(){
  Prepare();Verify();EditorUserBuildSettings.buildAppBundle=false;EditorUserBuildSettings.exportAsGoogleAndroidProject=true;
  Directory.CreateDirectory("builds/AndroidGradle");
  var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Main.unity"},locationPathName="builds/AndroidGradle",target=BuildTarget.Android,options=BuildOptions.Development|BuildOptions.AcceptExternalModificationsToPlayer});
  File.WriteAllText("validation/analytics-android-export-summary.json",JsonUtility.ToJson(new BuildSummary{result=report.summary.result.ToString(),bytes=(long)report.summary.totalSize,errors=report.summary.totalErrors,warnings=report.summary.totalWarnings,engine=Application.unityVersion},true));
  if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Android analytics export failed");
 }
 public static void BuildAndroid(){Prepare();Verify();EditorUserBuildSettings.buildAppBundle=false;EditorUserBuildSettings.exportAsGoogleAndroidProject=false;PlayerSettings.Android.useCustomKeystore=false;PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);Directory.CreateDirectory("output/1.0.15");var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Main.unity"},locationPathName="output/1.0.15/ArrowLogic-1.0.15-test.apk",target=BuildTarget.Android,options=BuildOptions.Development});File.WriteAllText("validation/android-build-summary.json",JsonUtility.ToJson(new BuildSummary{result=report.summary.result.ToString(),bytes=(long)report.summary.totalSize,errors=report.summary.totalErrors,warnings=report.summary.totalWarnings,engine=Application.unityVersion},true));if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Android build failed");}
 [Serializable] class BuildSummary{public string result,engine;public long bytes;public int errors,warnings;}
}
