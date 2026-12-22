# 原UI游戏逻辑复刻：本地开发版

已按用户选择使用Unity 2022.3.62f2c1/C#建立独立工程；原包版本2022.3.62f3c1，版本差异已记录。本次原UI用于本地开发基线，非公开发布成品。

启动：`bash tools/run_local.sh`；也可打开 `builds/ArrowLogic.app`。编辑器打开本工程根目录，场景Assets/Scenes/Main.unity。构建：`bash tools/build_local.sh`。

已实现：原100关数据、固定方向蛇形箭头、连续移动、碰撞回退/条件扣血、胜负/奖励/下一关、提示、辅助路线、镜头缩放/拖动、设置与重开、基础任务领取、独立持久化。原UI保留19个预制体层级映射、167 Sprite/精确尺寸、字体；17段原音频已解码载入。服务按用户决定不可用，不伪造广告或付款成功。

验证：C#真实编辑器编译；4790条核心/资源断言；全100关源JSON逐字节一致；Metal Player通过EventSystem依次完成1–20关，358次箭头输入，未跳关/强制胜利。最终玩法构建以timeScale=4复跑，正常游戏速度为1；输入直接派发给BoardGraphic，尚非原生触屏端到端验证。见[逐关记录](LEVEL-PLAYTHROUGH.md)、validation/playthrough/results.txt与player-final.log。

未完成：Spine教程、20个粒子、连击高亮与奖励飞钱完整行为、精确动画曲线/时序、完整多语言、全部提现本地阶段、任务每日/累计全部细则、全页面交互与音频实听、Android正式签名/AAB和实机（测试APK见本轮更新）。第35与93关保持原数据，93关模型108/116停滞；没有偷偷修关。不能称全游戏完整复刻或发布验收通过。

服务入口禁用是用户已选差异；原样UI资源仅作为本地开发资料。正常存档与验证存档分开，不读写原手机数据。全程沿用用户停止手机操作的要求。

截图和分辨率矩阵由真Player生成，UI问题修复后另跑--verify-ui；截图不能证明全部业务已通过。资源与导入方式见[RESOURCE-MAP](RESOURCE-MAP.md)，具体待办见[IMPLEMENTATION-STATUS](IMPLEMENTATION-STATUS.md)。

已知开发限制：旧版问题已在1.0.1处理：档位选择、任务每日/生涯筛选现已接通；账号录入与提现页UI/交互已在1.0.16还原（见下），但提现仍为本地占位、不接支付，阶段/排队/播报运营逻辑按用户选择不还原。


## Android 1.0.1测试包更新

本轮已完善每日/生涯任务、当天重置、按余额区间任务奖励、领取防重、奖励连击/高亮、档位选择、存档备份恢复、后台计时与返回键处理。核心/资源断言4804条通过，Mac Player前20关358次输入通过，任务分页/领取确认另有运行记录。

测试APK：[ArrowLogic-1.0.1-test.apk](../output/1.0.1/ArrowLogic-1.0.1-test.apk)，独立包名local.arrowlogic.replica、versionCode2、IL2CPP/arm64、minSDK24/target36，按用户选择Android调试签名。构建命令tools/build_android.sh，核验tools/verify_apk.py。签名/结构/哈希见[Android交付记录](ANDROID-1.0.1.md)和output/1.0.1/build-info.json。

未生成AAB或正式签名包；未安装手机/Android运行验收，不能把构建成功等同可用性全部通过。原UI仅本地开发用途，完整原版复刻待办继续保留。


1.0.2修复消除奖励可视反馈：7钞票散开飞向余额、金额冒字/余额脉冲及末根结算等待，本地Player验证通过；调试签名APK与核验详见[Android1.0.2](ANDROID-1.0.2.md)。原粒子全量迁移仍未完成。

1.0.3修复Try Again触摸无命中与共享AudioSource引起的连消音高互相影响，4843断言及两分辨率失败重开/音效隔离验收通过，11/11包检查通过，见[交付说明](ANDROID-1.0.3.md)。

1.0.4 单琴键音、1.0.5 碰撞音区分、1.0.6/1.0.7 碰撞震动、1.0.8 去除全部广告逻辑、1.0.9–1.0.15 任务中心红点/领取按钮/主页红点/Tab重复点击/横向进度条/设置开关修复，详见[实现状态](IMPLEMENTATION-STATUS.md)与对应 Android 交付记录。

## 1.0.16提现页UI与交互还原（不接支付）

用户要求参考原工程完善提现页，范围确认为"UI与交互还原，不接支付"。按原 `UIWithdraw`/`UIEnterAccount` 与原英文文案还原：余额/差额/可提现文案，500/1000/2500 三档选择、Checkmark 联动、进度条与钱包图标按 `gold/tier` 联动，PayPal/CashApp/Venmo/Zelle 四类账号录入面板（两个输入框本地保存）。点击提现仍只弹本地占位提示，未接支付、未恢复阶段/排队/播报运营逻辑、未引入任何广告。

真 Player 验证 `--verify-withdraw` 通过（文案、档位、进度/钱包、四类型账号本地保存、支付不可用提示），证据见 validation/withdraw/PASS.txt 与截图。Web 验证发现并修复 WebGL/IL2CPP 下 `GameAudio.Play()` 的音频对象比较崩溃（`v != piano` 改为 `ReferenceEquals`），该缺陷原本会让所有弹窗在 WebGL 崩溃；重建后 headless Chrome 打开提现页与账号面板 `EXCEPTIONS=[]`，截图 validation/withdraw/final-web-withdraw.png、final-web-account.png 文案布局正确。本轮仅重建 WebGL 供 Web 验证，未主动打包 Android；正式 WebGL 场景不含验证组件。账号卡片与选中图标按反馈多轮微调（卡片 320×150，选中对勾 28×28 于右下角）。

## 1.0.17 Support 客服反馈页（接入真实接口）

参考 `/Users/wuwenbo/work/ArrowTrek` 补齐 Support 页并保持紫色提现页主题：提现页标题栏右上角新增 Support 入口，点击打开客服反馈页（Contact Support / Feedback 多行框 / Email 框 / Submit feedback / 邮箱链接），配色沿用工程现有紫色精灵。新增 `Assets/Scripts/View/SupportView.cs`。

与 1.0.16 的本地占位不同，本页**接入真实接口**：先 `POST /api/track/game-event` 取 `userCode`（X-Api-Key + X-Session-Id + deviceId），再 `POST /api/user/suggestion/submit` 提交 `{userCode,email,content}`；userCode 本地缓存，含超时/防重复/格式校验。Web 验证经 headless Chrome 完整走通入口→填写→提交，两次接口均返回 200，提交成功显示 `Thanks! We'll get back to you soon.`，`EXCEPTIONS=[]`，证据见 validation/support/01~04.png 与 tools/cdp-support-verify.js。提现本身仍为本地占位（不接支付），未主动打包 Android。

## 通关成功弹窗动画

按原 `UIGameSettlement` 的 DoTween 时间线补齐：root 0.2s OutBack 弹出；light→money→title→claim 四组各 0.35/0.35/0.30/0.30s 顺序淡入；m_imgLight 6s 一圈持续旋转；序列完成后 m_tfMoney 以 1↔1.05、0.8s/段 InOutSine 呼吸；Claim 时 0.2s InBack 缩到 0 后换关。广告组已随 1.0.8 移除，不驱动；另按原 3 个 UIParticle / 5 个 ParticleSystem 参数接入彩带礼花（左右 Cannon+Confetti 各 16+45，顶部 Rainbow 雨 32/s×10s，原生 Trail）并用透明 RenderTexture 显示；原 UI_LogoShine 材质高光未复刻。Mac Player `--verify-settlement-anim` 通过（峰值 1.100、0.350/0.700/1.000/1.299s、旋转 79°、呼吸 1.0000/1.0500、0.217s 关闭），`--verify-fx` 与 20 关 `--verify-game` 回归通过；断言 4953 条，WebGL 已重建。详见[结算弹窗动画](SETTLEMENT-ANIMATION.md)。

## Support 页改为全屏页面（背景变形修复）

按用户反馈，Support 不再是居中弹窗：去掉半透明遮罩与 900×1500 面板，根节点铺满 Canvas 且置顶，不透明米白偏紫背景 + 深紫标题栏（返回 + Support），内容从标题栏下方流式排布，点返回回到提现页。

同时修复输入框与底部按钮的背景变形：`original-ui.json` 精灵 border 为 0，`Image.Type.Simple` 把 728×99 输入框、458×138 提交按钮按目标尺寸非等比拉伸导致圆角变形；改为运行时从原纹理生成带 border 的九宫格 Sprite（`Sliced()`，输入框 50/48/50/48、按钮 60/45/60/45）并配合 `Image.Type.Sliced`，圆角与装饰点保持原始比例。另修正了内容标签的对齐偏移（文字曾被裁到屏幕外）。

WebGL 已按最终代码重建，headless Chrome 验证 `EXCEPTIONS=[]`，截图见 `validation/support/02-support-page.png`（页面）与 `05-back-to-withdraw.png`（返回提现页）。接口链路未改，仍为 1.0.17 的真实提交；提现本身仍是本地占位，未主动打包 Android。

## 1.0.18 Withdrawal 页面改为 ArrowTrek 布局 + 真实提现接口

按用户要求，Withdrawal 页不再沿用 1.0.16 的原工程三档弹窗，改为 ArrowTrek `CashView` 的布局与交互，并经用户确认**完整接真实提现接口**（此前「不接支付」的范围约束在本项上放开；广告与阶段/排队/播报运营逻辑仍不还原）。紫色主题保持不变。

新增 `WithdrawUi.cs` / `WithdrawView.cs` / `WithdrawFeeView.cs` / `WithdrawWaitView.cs` / `WithdrawApi.cs`；`GameApp.Withdraw()` 改为打开新的全屏提现页，存档 `withdrawTier` 归一化改为 8 档并新增 `withdrawMethod/sharedAccount`。页面链路：余额卡 → 提现方式下拉（PayPal/Cash App/Venmo/Zelle）→ 行内账户邮箱（必填 + 格式校验 + 跨平台公用账号）→ 8 档位 2×4 → Confirm → 平台费说明页 → 等待支付页（15 分钟倒计时 + 真实支付方式与金额）→ 下单打开三方收银台。

真实接口：`GET /api/game-order/goods` 取金额/币种/支付方式，`POST /api/game-order/submit` 下单取 `orderNo/checkoutUrl`，前置 `POST /api/track/game-event` 换 userCode；统一 `X-Api-Key`/`X-Session-Id`，只认 `code===200`。与 1.0.17 Support 页用同一套基址与凭据。

Web 验证：WebGL 重建通过；`tools/cdp-withdraw-v2-verify.js` 全流程 headless Chrome 验证 `EXCEPTIONS=[]`，`game-order/goods` 200 并返回 $1.99、Debit Card/PayPal，`DROPDOWN_OPENED=true`，截图 `validation/withdraw-v2/01~05.png`。**未触发 `game-order/submit`**（避免真实下单），该接口代码已接入；Unity/WebGL 无原生收银台结果回调，故不自行扣金币。本轮未主动打包 Android。

## 1.0.19 Withdrawal 标题栏微调

左侧返回按钮换回原工程 `uiwithdraw` 面板的 `btn_return` 返回箭头（粉底白色左箭头）；右侧 Support 换成自定义椭圆形（胶囊）背景——纯代码程序化生成纹理，紫色渐变高光 + 浅紫描边，九宫格切片保证两端圆弧不拉伸变形，白色 Support 文字居中。仅改标题栏视觉，交互与真实接口链路不变。WebGL 重建与浏览器全流程验证通过（`EXCEPTIONS=[]`），截图见 `validation/withdraw-v2/01-withdraw-page.png`。

1.0.19a：按用户反馈把 Support 椭圆圆弧加大——胶囊改真椭圆（上下也带弧线），按钮高度 89→108，两端圆弧半径 44.5→54，程序化纹理与渐变描边不变。WebGL 重建与浏览器全流程验证通过。

## 1.0.20 Withdrawal 视觉调整（圆弧 / 下拉对齐 / 纯色档位）

Support 按钮两端圆弧半径改为 36（圆角矩形程序化背景，不再用椭圆）；渠道下拉窗口与选择框左边缘对齐；选中渠道在选择框内展示为「左侧 logo + 渠道名字」；8 个提现档位卡改为纯色圆角背景 + 纯色绿色选中描边，去掉贴图渐变/阴影。共用 UI 工具重构为 `Shape()` / `RoundRect()` / `SolidRoundRect()` / `RoundRectOutline()`。WebGL 重建与浏览器全流程验证通过（`EXCEPTIONS=[]`），截图见 `validation/withdraw-v2/01~03.png`。

## 1.0.21 渠道下拉圆角与选中效果

下拉弹窗改圆弧形纯色底 + 圆弧形浅紫描边，4 个渠道 item 改圆弧形纯色卡片，选中项显示浅绿圆角底 + 绿色圆角描边 + 绿色对号（未选中时无高亮）。验证脚本补「选中后展开下拉」截图，并修复 Unity 场景加载完成前 SendMessage 被丢弃的时序问题（ready 后等待 3 秒）。WebGL 重建与浏览器全流程验证通过（`EXCEPTIONS=[]`，接口 200）。


## 1.0.22 Withdrawal 返回按钮重设计

按确认的紫晶圆角返回键素材替换提现页标题栏左侧粉色圆形 `btn_return`：108×108、R36、紫渐变+浅紫内描边+白色 chevron，与右侧 Support 同高；按下 0.94 缩放 + pressed 精灵提亮，抬起恢复；点击仍 `CloseModal()`。素材与 before/after、设计总览在 `docs/design/withdraw-back/`。`--verify-withdraw-back` 本地 Player 通过（精灵切换/缩放/点击关闭），`tools/cdp-withdraw-v2-verify.js` 全流程通过（DROPDOWN_OPENED=true，EXCEPTIONS=[]，goods 200），WebGL 已重建（0 errors / 1 warning，5027 断言）。未打 Android 包。

## 1.0.22 支付渠道图标替换为 ArrowTrek 图标

按用户要求并经确认，提现页渠道图标与渠道列表一起对齐 ArrowTrek：从 `assets/resources/CashPlatFake` 复制 PayPal / Cash App / mastercard / amazon 四张 276×124 整卡图到 `Assets/Resources/WithdrawIcons/`，`WithdrawUi.PlatformIcon()` 运行时生成 Sprite；`PLATFORMS` 和存档归一化同步改为这 4 个渠道，原工程 Venmo/Zelle 卡图不再使用。主工程被 Unity Editor 占用，故用独立临时副本构建 WebGL 后拷回产物（仅副本跳过与产物无关的编辑器单测）。浏览器全流程验证通过（`EXCEPTIONS=[]`，接口 200），截图见 `validation/withdraw-v2/02-method-dropdown.png`、`03-withdraw-filled.png`。


## 1.0.23 Support 页面返回键使用新设计

复用 **1.0.22** 的紫晶圆角返回键（同 108×108 / R36 / pressed 精灵 / 0.94 缩放）：新增共用 `WithdrawUi.DesignBackButton`，WithdrawView 与 SupportView 都用它；Support 的 `btn_back` 由旧粉色 X（SP_BACK）换为新素材，点击行为仍返回 `WithdrawView`。`--verify-withdraw-back` 的 Support 断言通过，WebGL CDP 截图为 `validation/withdraw-back-button/support-after.png`（无旧粉色、EXCEPTIONS=[]）。WebGL 重建 5066 断言，0 errors / 1 warning；未打 Android 包。

## 1.0.23 提现提交 Email 校验

提现页提交时按 ArrowTrek `ValidateUtil.isEmail` 的规则严格校验收款邮箱（长度 ≤100、本地段字符白名单、域名至少两段、TLD 2~24 位字母、禁连续点/空格），顺序为平台 → 必填 → 格式 → 余额。校验失败停在原页：邮箱输入框标红 + 紫色圆角提示条（2.4 秒消失），非法值不写入存档，也不会把提现页关掉（原 `Notice` 会先 `CloseModal` 销毁页面，已改为页内 Toast）。Web 验证覆盖 12 个邮箱用例与非法/空/合法三条提交路径，`EXCEPTIONS=[]`，截图见 `validation/withdraw-v2/03a-email-invalid.png`。


## 1.0.24 提现流程后续页面返回键统一

Platform Fee（WithdrawFeeView）与 Waiting for Payment（WithdrawWaitView）也改用同一紫晶圆角返回键（108×108，pressed 精灵 + 0.94 缩放）；至此 Withdraw / WithdrawFee / WithdrawWait / Support 四处返回按钮全部使用新设计。`--verify-withdraw-back` 扩展通过（5085 断言）；WebGL CDP 全流程 `EXCEPTIONS=[]`，`validation/withdraw-v2/04-cash-fee.png`、`05-cash-wait.png` 可见新按钮，旧粉色像素为 0。未打 Android 包。


## 1.0.25 提现支付页重排（CashWait 上下两块 + 纯色值）

确认 `WithdrawWaitView` 已接 `GET game-order/goods`（`WithdrawApi.RequestGoods`，响应用于金额/币种/支付方式；未点 Pay Now 不调 submit）。布局对齐 ArrowTrek CashWait 并拆成上下两部分：上为 940×400 金额卡（大金额 + `Time Remaining: mm:ss` 胶囊），下为 940×960 白色面板（`Select Payment Method`、方式行、Status、`Pay Now` 绿色按钮）。本页全部用 `SolidRoundRect`/`RoundRectOutline` 的纯色值绘制（无 SP_CURRENT/SP_SUBMIT/SP_CHECK 图片），选中行浅绿底+绿描边。`--verify-withdraw-back` 新增 Wait 布局断言通过（5086 断言）；`tools/cdp-wait-page-verify.js` 实测 goods 200、`goods ok amount=1.00 USD methods=2`、EXCEPTIONS=[]；截图 `validation/withdraw-v2/05-cash-wait.png`。

## 1.0.26 邮箱真实输入归一化

用户反馈「邮箱 123@email.com 提示 Please enter a valid email address.」。诊断结论：正则本身判定 `123@email.com` 合法，但复制粘贴/输入法常夹带零宽空格 U+200B、BOM、全角＠／数字／字母，肉眼看完全相同却被严格正则拒绝（`Trim()` 无法去除）。现于提交前统一归一化并回写输入框：全角 ASCII 转半角、去零宽字符、控制字符转空格、Trim；`EMAIL_NORMALIZED` 日志打印原文字符码便于定位。失焦校验不再弹误导性 Toast，只保留红框，提交时再给明确反馈。

Support 页 Email 也复用同一归一化（避免全角＠误报同样文案），探针留空反馈时提示为 `Please fill in both fields.` 而非 `Please enter a valid email address.`，未触发 `suggestion/submit`。

WebGL 重建 0 errors；回归 17 个邮箱用例全过，`123@email.com\u200b` 成功归一化并走到费率页（`WITHDRAW_ACCEPT`），`EXCEPTIONS=[]`、接口 200。重建后需清 UnityCache IndexedDB，否则新旧 wasm/data 混用会在启动时栈溢出。未打 Android 包、未触发 `game-order/submit`。

## 1.0.27 提现支付页 Pay Now 改用原工程绿色按钮背景

Waiting for Payment 的 `Pay Now` 背景从纯绿色圆角改为原工程绿色按钮贴图 `-h-btn_submit_di`（`SP_SUBMIT`，与提现页 Confirm、费率页 OK 同一张），运行时九宫格 `Sliced` 避免 860 宽拉伸导致两端圆弧变形；文字、点击与禁用态不变，其余面板仍是纯色值绘制。WebGL 重建 0 errors，`cdp-wait-page-verify.js` 与提现全流程回归 `EXCEPTIONS=[]`、goods 200，截图 `validation/withdraw-v2/05-cash-wait.png` 可见新按钮。未打 Android 包、未触发 `game-order/submit`。


## 1.0.27 支付页底部操作区 + 支付渠道图标

`WithdrawWaitView` 的 `Status` 提示文案与 `Pay Now` 移入底边锚定的 `Footer`（页面底部）；支付方式行新增渠道图标（新复制 ArrowTrek CashPlatFake 的 card/gpay/UPI + 已有 PayPal 等，`WithdrawUi.PaymentMethodIcon(paymentCode)` 按 paymentCode 取图，130×62，带图标时文字右移）。`--verify-withdraw-back` 断言 Footer 子级与 Method_0/Icon；CDP 实测 goods 200、2 个方式、EXCEPTIONS=[]；截图 `validation/withdraw-v2/05-cash-wait.png`。


## 1.0.28 Pay Now → game-order/submit → 原生收银台 → 成功/取消完整链路

`WithdrawWaitView.OnPay` 提交真实下单；Android 走移植自 ArrowTrek 的 `PayWebViewActivity`（WebView + ArrowTrek://…/pay/success|cancel 深链 + Google Pay 外部 Chrome 兜底），新增 `ArrowPlayerActivity`、`PayWebBridge`、`AndroidPayWeb` postprocessor 自动写 Java/Manifest。success 扣金币并弹 `WithdrawSuccessView`（Request Submitted… / OK 回 WithdrawView）；cancel/fail 留页不扣款。CDP 真接口实测 game-order/submit 200（orderNo=2135035034193592321）并截图 06-pay-submitted.png；`--verify-withdraw-pay` 通过；Android Gradle assembleDebug 成功（validation/withdraw-pay/launcher-debug.apk）。
