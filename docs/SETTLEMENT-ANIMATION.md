# 通关成功弹窗动画与彩带粒子（UIGameSettlement）

用户反馈：每关成功通过后弹出的成功弹窗缺少动画。本次只改 `ArrowCashReplica`，按原包
`UIGameSettlement` 的 DoTween 时间线还原；随后按用户追加要求把原包 3 个 `UIParticle` 下的
5 个 `ParticleSystem` 彩带/礼花效果也接回 Unity 工程。

## 原包证据

原包：`../base.apk` + `../split_config.arm64_v8a.apk`（Unity 2022.3.62f3c1，IL2CPP）。反汇编在
`../base-analysis-20261130/evidence/disassembly/`，Unity 对象在
`../base-analysis-20261130/evidence/unity/objects.json` + `objects/`（uigamesettlement 文件 3ec5ecb…）。

| 原方法 | 证据 | 行为 |
| --- | --- | --- |
| `UIGameSettlement.OnCreate` | `24260-UIGameSettlement-OnCreate.txt` 0x1c64cac–0x1c64d9c | 对 m_imgLight / m_tfMoney / m_goTittle / m_btnClaim / m_btnNoAD / m_btnWatchAD / m_btnFalseNoAD 调 `GetOrAddCanvasGroup`，得到 7 个 `_xxxCanvasGroup` 字段 |
| `UIGameSettlement.OnRefresh` | `24259-UIGameSettlement-OnRefresh.txt` 0x1c6485c–0x1c64898 | 对 m_imgLight 调 DOLocalRotate：起点 (0,0,0)、终点 (0,0,-360)、时长 6s（代码内 `fmov s3,#6.0`）、RotateMode 参数 3、`SetEase(1)`=Linear、`SetLoops(-1)` |
| `UIGameSettlement.PrepareIntroVisuals` | `24265-UIGameSettlement-PrepareIntroVisuals.txt` | 7 个 CanvasGroup 的 alpha 全部设为 0 |
| `UIGameSettlement.OnShowAnimation` / `<OnShowAnimation>d__31.MoveNext` | `24262-…`、`24287-<OnShowAnimation>d__31-MoveNext.txt` | 见下方时间线 |
| `UIGameSettlement.FadeGroup` / `AppendFade` | `24268-…`、`24269-UIGameSettlement-AppendFade.txt` | FadeGroup 新建 Sequence 并依次 AppendFade 三组；AppendFade 跳过空/非 active 的组，对组内 transform 调 `TransformExts.DOFadeIn` |
| `TransformExts.DOFadeIn` | `20328-TransformExts-DOFadeIn.txt`（native 0x1bbec64） | `SetAlpha(0)` → `DOFade(1, duration)` → `SetUpdate(true)`（unscaled）；DOFade 未改 ease，DOTween 默认 OutQuad |
| `UIGameSettlement.OnCloseAnimation` / `<OnCloseAnimation>d__32.MoveNext` | `24263-…`、`24285-<OnCloseAnimation>d__32-MoveNext.txt` | 停计时/心跳/入场，Kill tween，然后 root `DOScale(Vector3.zero, 0.2f)`、`SetEase(InBack)` 并 await |
| `<OnShowAnimation>b__31_0` | `24280-UIGameSettlement-<OnShowAnimation>b__31_0.txt` | 入场序列完成后对 m_tfMoney.transform 调 `DOBreathe(scale 1.05, duration 0.8, delay 0, unscaled)`，再 PlayWatchAdHeartbeat（广告入口，已在复刻中移除） |

原常量取自原 ELF 只读池：`0.35`（0xbae494）、`0.30`（0xbae724）、`0.2`（0xbae68c）、
`1.05`（0xbae5a4）、`0.8`（0xbae508）。时间线：

1. 停旧入场；root localScale 归零；7 组 alpha 归零。
2. `await root.DOScale(Vector3.one, 0.2f).SetEase(OutBack)`（用 scaled time）。
3. 弹出完毕才开始 `_introSequence`（用 unscaled time，OutQuad）：
   `light 0.35s → money 0.35s → title 0.30s → claim 0.30s`；
   之后是 `noAd → watchAd → falseNoAd`，每组 0.30s，但 1.0.8 已按用户要求从 UI 基线删除三个广告按钮。
4. 整个序列完成后，m_tfMoney 的 scale 从 1 到 1.05 再回 1，每段 0.8s、InOutSine、无限循环（unscaled time）。
5. m_imgLight 从面板刷新起持续旋转（scaled time）；关闭时 root 从当前 scale 用 0.2s InBack 缩到 0。

## Unity 实现：弹窗时间线

- 新增 `Assets/Scripts/View/SettlementAnimation.cs`：不引入 DOTween，按原缓动公式和时间/更新方式
  驱动的 `Update` 状态机（OutBack、InBack、OutQuad、InOutSine 均为 public static，供断言）。
- `GameApp.Settlement()` 找到 `Open("uigamesettlement")` 返回的 blocker 内的真实面板根
  `OriginalUi.Find(p.transform,"UIGameSettlement")`，把 `SettlementAnimation` 挂在它上面
  （blocker 本身只当遮罩，不被缩放）。`Initialize` 给
  m_imgLight / m_tfMoney / m_goTittle / m_btnClaim 各加 CanvasGroup（复刻的 OriginalUi 构建器不建 CanvasGroup），
  置 alpha=0、root scale=0，并按原 `OnRefresh` 的常量启动光效旋转。
- 阶段顺序：OutBack 0→1（0.2s，scaled）→ 4 组顺序淡入（各 0.35/0.35/0.30/0.30s，unscaled）
  → m_tfMoney 呼吸（1↔1.05，0.8s/段，unscaled）；光效 6s 一圈，持续旋转。
- `GameApp.Claim()` 改为先 `settlementAnim.Close(...)`（当前 scale → 0，0.2s，InBack，scaled），
  完成回调里才 `LoadLevel(Save.stage+1)`；奖励入账、防重 `rewardClaimed` 与换关数据不变。
  `CloseModal()` 清空 `settlementAnim`；`LoadLevel` 照旧 `StopAllCoroutines` + CloseModal。
- **关闭闪黑修复（追加）**：DOTween 的 `DOScale(current → Vector3.zero, 0.2, InBack)` 是
  `from + (to-from)*InBack(u) = closeFromScale*(1-InBack(u))`。此前误写成
  `closeFromScale*InBack(u)`，点击 Claim 后 root 从 1 跳到 0，随后沿 InBack 从 0 涨回近 1，
  最后才清零——成功弹窗消失前重现一帧（用户报告的“黑色元素闪了一下”）。已改为
  `1-InBack(u)`。`--verify-settlement-anim` 逐帧保存 `close-frame-0000..`：
  scale 1.000→1.086→0.951→0.607→（销毁），平均亮度 55.8→57.0→70.0→155.1→207.8，
  并新增“降到初始值以下后不得反弹 >0.15”的断言。
- 广告入口相关的 `_noAd/_watchAd/_falseNoAd` 组和 `PlayWatchAdHeartbeat` 在复刻中不存在，
  所以只驱动当前仍存在的 4 个组（与原代码对 inactive 组 `AppendFade` 会直接跳过的行为一致）。
- `SettlementAnimation` 第一次 `Update` 只把 `primed` 置位而不推进时间：创建彩带相机/RT 的首帧
  可能有较长 frame time，不能让这一帧的 `Time.deltaTime` 直接把 OutBack 弹窗跳过去。
- `tools/build_local.sh` 补 `-buildTarget StandaloneOSX`。当前工程上一次可能以 WebGL 为活动目标；
  原 `RecoveryBuild.Prepare()` 仅在 activeBuildTarget 非 Android/WebGL 时把 `LocalPlayVerification`
  加进场景，不带该参数会构建出「不含验证组件」的 Mac 包，`--verify-*` 无法运行。

## 彩带：原包 3 个 UIParticle / 5 个 ParticleSystem

原 `uigamesettlement/m_goWinParticle` 下三个 `Coffee.UIExtensions.UIParticle`（对象 27/16/38，
`m_Scale3D` = 100 / 100 / 80，`AutoScalingMode.Transform`）。每个 UIParticle 的 `m_Particles`：

| UIParticle 根（原 RectTransform） | 子层级（原 localRotation/localScale） | ParticleSystem（对象 path id） |
| --- | --- | --- |
| `ParticleConffeti`，锚点中心 (-600,-309)，rotation z=-35°，scale 100 | `NAConfettiCannonRainbow (1)`：rotX -90°、scale 3 → `Confetti`：scale 1 | Cannon **66** / Confetti **62** |
| `ParticleConffeti (1)`，(600,-309)，rotation z=+35°，scale 100 | 同上 | Cannon **64** / Confetti **65** |
| `ConfettiBlastRainbow`，顶端锚点 (0,+80)，scale 80 | `NAConfettiRainRainbow`：scale 2 | Rain **63** |

原参数（UnityPy 读取对象 62–71，`evidence/unity/objects.json` 的 `local_*` 与对象原始 bin）：

- **NAConfettiCannonRainbow（64/66）**：Cone 15°、radius .01、radiusThickness 1；burst 16 @ t=0；
  lifetime .15–.3s；startSpeed 3–16；startSize .04；gravity .3；sizeOverLifetime 1→0；
  rotationOverLifetime ±.5236；LimitVelocity limit 0/dampen .15；Trail 开启（lifetime .2s、
  minVertexDistance .05、ratio .5、widthOverTrail 1→0、sizeAffectsWidth/inheritParticleColor）；
  原生 RenderMode=Stretch、alignment=View、sortingOrder 500。
- **Confetti（62/65）**：Cone 10°、radius .04；burst 45；lifetime .8–1.6；speed 1–19；
  gravity .1–.3；startSize3D x .1、y/z .1–.2；每轴 startRotation 0–2π；
  `startColor` 是 5 色 Gradient（白@0 → 洋红@.2651 → 绿@.5125 → 青@.7246 → 黄@1，alpha 1→1），
  且 `MinMaxGradient.minMaxState=4` = **RandomColor**（每粒子随机取渐变上的颜色；不是值=1 的
  Gradient 模式——后者按粒子系统当前年龄取色，burst 时会让 45 个粒子全是白色）；
  sizeOverLifetime 曲线 [0:.49537, .49137:1, .77711:.95407, 1:.01198]（原切线）；
  rotationOverLifetime z = π × [(1→.52596) 与 (-.92547→-.56386)]（双向随机）；
  velocityOverLifetime.z=.5；LimitVelocity limit .5/dampen .15；
  RenderMode=Billboard、alignment=World、sortingOrder 500。
- **NAConfettiRainRainbow（63）**：Box shape scale (12,.2,1)、angle 10、radius .91、
  radiusThickness 0、randomDirectionAmount 1；rateOverTime 32/s；duration 10s、loop；
  lifetime 2–10；speed 1；gravity .1–.4；startSize3D .1×(.1–.2)×(.1–.2)；
  随机三轴 startRotation；相同 5 色 Gradient；sizeOverLifetime [0:.17365,.49137:1,.77711:.95407,1:.01198]；
  相同 rotationOverLifetime；LimitVelocity limit 2/dampen .15；原 simulationSpace=World、scale 80。
  原始 renderer sortingOrder=0。
- 5 个 ParticleSystem 均 playOnAwake，粒子上限 1000；原预制体中的 `ParticleSystemRenderer.m_Enabled=false`
  是 Coffee.UIParticle 接管烘焙渲染的状态，不是禁用的效果。原 renderer 的材质为 `UI_LogoShine`
  （自定义 UI 光泽 shader）；复刻没有引入该第三方 shader，改用白底顶点色无光照
  `Resources/Recovery/ConfettiUnlit.shader` 输出同一粒子顶点色，未宣称逐像素复刻原 shader 高光。

### Unity 实现：彩带

- 新增 `Assets/Scripts/View/SettlementConfetti.cs`（挂在同一个 `UIGameSettlement` 根）：
  - 不改 UI 资源，不引入 Coffee.UIParticle 包。在 `m_goWinParticle` 下按原层级重建 3 条发射器链，
    运行时 AddComponent 5 个 `UnityEngine.ParticleSystem`，逐项设置上表的 Main/Emission/Shape/
    Initial/Size/Rotation/Velocity/LimitVelocity/Trail/Renderer 字段。
  - 原 `m_Scale3D` 100/100/80 通过把 top-level UIParticle 节点 localScale 设为该值实现（子节点仍是
    原 3/2）；ParticleSystem 的 `main.scalingMode=Hierarchy` 与 `simulationSpace=Local`。
  - **重力补偿**：Unity 在 Local/Hierarchy 下会把世界重力按 hierarchy lossy scale 换到 local，
    实测会弱 150×（左右）/80×（rain）。因此 `gravityModifier = 原值 × (scale3D × childScale ×
    canvas.scaleFactor)`（左右 150，rain 80），下落速度与原 UIParticle 的“scale 模拟 1 + 最后烘焙
    mesh × scale”视觉等效。
  - 渲染：新增正交 `Camera` + 透明 ARGB32 `RenderTexture`（Screen.width×Screen.height）；
    非 raycast 的 `RawImage` 显示 RT，挂在 **UIGameSettlement 根内、`Mask` 之后**（原 `m_goWinParticle`
    的绘制顺序）。相机与发射器层级是 root 的子级；相机 orthoSize 乘上 `|root.localScale.x|`
    抵消 root 的 pop 缩放，RawImage 自身再由 root 缩放一次——与原始 Canvas 网格“只被 root 缩放一次”
    等价的补偿。相机只看到原生 `ParticleSystemRenderer`（Stretch/Billboard + Trail），UI 由 Overlay
    Canvas 照旧绘制。
  - **此前粒子显暗的原因**：v1 把 RawImage 放在 blocker（UIGameSettlement 之外）最底层，
    被根内全屏 `Mask`(黑 .882) 盖住，粒子只剩 12% 亮度。现已移到 Mask 上层（仍在 title/claim
    之下），并要求 `View.siblingIndex > Mask.siblingIndex`（验证断言）；RawImage/Camera 随
    `CloseModal` → `Destroy(blocker)` 一起释放。**背景遮罩**：`GameApp.Open` 的 ModalBlocker
    额外 (0,0,0,.6) 会与 Mask 叠加。现把 blocker alpha 置 0（仅保留 raycast），并**按用户要求
    再把 Mask 的 alpha 从原包 0.882 下调到 0.80**（更透明一点）。截图背景像素约 32–51
    （0.80 × 白底背景），粒子不再被 Mask 压暗。
  - 原 `m_Positions/AnimatableProperties/MeshSharing` 均为默认（无）。Rain 原 simulationSpace 是
    World，复刻统一 Local（父子无独立旋转，运动等价）；原颜色 `ColorOverLifetime` 为纯白（无变化）不写。
- `Packages/manifest.json` 新增 `com.unity.modules.particlesystem`（编译 ParticleSystem）与
  `com.unity.modules.physics`（提供 `Physics.gravity`；缺失时粒子重力为 0）。由于本轮其它并行源码
  （SupportView）还用了 UnityWebRequest，manifest 同时补了 `com.unity.modules.unitywebrequest`。
- 仍未迁移：原 20 个 ParticleSystem 中除 uigamesettlement 这 5 个外的三、其它界面的粒子；本次范围是
  用户指定的成功弹窗彩带 5 个与 UIParticle 渲染行为。未复刻原 `UI_LogoShine` 材质的高光
  （见上）；原 UIParticleInspector 的 MeshSharing/Attractor 等本面板未配置的功能不涉及。

## 验证

- 编辑器 `RecoveryBuild.Verify`：OutBack / InBack / OutQuad / InOutSine 曲线、原动画常量、
  `uigamesettlement` 四个动画组 / CanvasGroup=4；彩带 3 个根节点存在、5 色 Rainbow gradient、
  `EmitterCount=5`、`CannonBurst=16`、`ConfettiBurst=45`、`RainRate=32`、scale 100/80；
  本轮当前 `validation/core-tests.txt` 共 4985 条通过（`validation/build-graphics.log` /
  `validation/build-webgl.log` 的 `RECOVERY_VERIFY_PASS 4985`）。
- 真 Unity Player `--verify-settlement-anim`（timeScale=1，540×1200）通过：
  `validation/settlement-animation/PASS.txt`、`trace.txt`、`intro-complete.png`、`money-breathe.png`。
  root 从 0 起，OutBack 峰值 1.100 / 0.267s；四组淡入完成 0.350/0.700/1.000/1.299s（多次运行约
  0.35 / 0.70 / 1.00 / 1.30s）；光效 79.0°；呼吸 1.0000–1.0500；Claim 0.201–0.217s 后进入第 2 关。
  彩带部分：5 emitters；16+45+16+45 的峰值断言（观测 peak=126）；
  pop 结束 RT 可见像素 6172（bbox 0,465–539,806，>500 断言）、intro 完成时仍 >0、
  再 1.7s 后可见 1077 像素且 rain peak≥50（>100 断言）；关闭后组件/Camera/View 均销毁的断言通过；
  新增 `View.siblingIndex > Mask.siblingIndex`（粒子在背景之上）与 Mask alpha=.80 的断言。
  `COLOR_STATS`：afterpop 时 ps1/ps3 各 45 个粒子中 44 个为彩色（`startMode=RandomColor`；
  此前误设为 Gradient 时 `colored=0`，样色仅 (255,249,255) 一类近白），断言 ColoredParticles≥20 通过。
- **彩色修复与背景修复（本轮追加）**：`startColor` 的 MinMaxGradient 改为 `ParticleSystemGradientMode.RandomColor`，
  与原始对象 `InitialModule.startColor.minMaxState=4` 一致；`left/right Cannon` 的原 startColor 是白色
  （minMaxState=0），所以白色那 16+16 个炮弹/拖尾本来就没有彩虹色。
  成功弹窗背景：原 `UIGameSettlement` 自带全屏 `Mask` Image (0,0,0,0.88235295)，是原面板唯一遮罩；
  `GameApp.Open` 复刻额外加的 ModalBlocker (0,0,0,0.6) 会把它叠成 0.9528（几乎不透明、发黑）。
  `Settlement()` 把该 ModalBlocker Image alpha 置 0（继续 raycast 拦截但不着色）；随后按用户
  “背景再增加一点透明度”把 Mask alpha 设为 0.80（原值 0.882）。现在背景只由这一层半透明黑提供。
  （以上具体像素数每次运行会因随机 seed 略有差异，断言的阈值固定。）
- 回归：`--verify-fx` 通过（`validation/effects-1.0.2/PASS.txt`）；`--verify-game` 20 关
  358 次 EventSystem 输入通过（`validation/playthrough/PASS.txt`、`results.txt`）。
- WebGL (IL2CPP) 用 Chromium CDP 重新验证 `tools/cdp-confetti-verify.js`（9222/9231 无关端口，
  540×1200，headless）：无 console exception。`validation/confetti-web/PASS.txt` +
  `states.txt` + `exceptions.txt`：`scale=0.00→0.41→1.00, light=0→0.92→1, money=0→0.89→1,
  title=0→0.92→1, claim=0→0.97→1, popping→fading→breathe`；`emitters=5, peak=126`，
  可见 RT 像素 1886→7149→…→811（多次快照），colored 90→113→…→107；截屏
  `confetti-web-burst.png`、`confetti-web-final.png`。CDP 还会对 Claim 发 SendMessage，确认
  `AFTER_CLAIM … stage=2 modal=False`（关闭结束，无残留）。
  重建命令 `bash tools/build_web.sh`，`validation/webgl-build-summary.json` 0 errors / 1 warning。
  浏览器测试是通过 `unityInstance.SendMessage('GameApp','Settlement')` 直接打开成功弹窗（不经过
  3 次真实点击）；真实逐关通关时序由上面的 Mac Player 验证。
