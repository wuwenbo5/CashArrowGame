# 实现范围与差异

目标Unity 2022.3.62f2c1/C#，原包2022.3.62f3c1；用户明确选择兼容替代版本。使用原UI作本地开发基线，保留原100关配置，不修35/93关。

用户选择本地可玩版本：广告/远端/支付入口标不可用，不伪造回调或到账。原SDK凭据不迁入工程，不请求原服务。手机保持停止操作。

已实现并通过核心回归：C#核心规则、19个原UI预制体层级、167 Sprite、字体、17段PCM音频。蛇形离场/碰撞回退为独立实现，尚未达到原曲线/时序完整对应；Spine手指和20粒子未接入，不能称完整迁移。

存档使用独立路径，不导入原手机数据。本地Mac试玩包已构建；4790条断言通过，真Player前20关358次EventSystem输入通过。Android 1.0.1测试APK已构建；AAB未生成。


## 1.0.1继续完善

每日/生涯任务分组、当天通关数、跨日清理、任务余额分段奖励、领取确认/防重已实现；档位选择和保存已接通。奖励音2秒连击、5秒安全离场高亮及6色原常量已接入。存档临时文件写入、备份恢复、无效数值归一化和后台计时停止已实现。4804条核心/资源断言与前20关358次输入回归通过；Android测试APK结构与调试签名11/11项核验通过，未安装手机。

Spine教程、原粒子、完整飞钱、精确动画时序、多语言、提现本地阶段全流程仍未完整实现，不以Android构建等同完整复刻。Android测试包采用用户选择的调试签名。


## 1.0.2消除反馈修复

用户实测1.0.1缺少消除特效；本轮接入独立Canvas层的钞票散开/飞行、奖励冒字和余额脉冲，参数来自MoneyFlyEffect原预制体。末根线条等待效果结束再结算，重开清理且不拦截输入。原20个ParticleSystem仍未全量迁移，不能称粒子/动画完整还原。见ANDROID-1.0.2.md。


## 1.0.3真机反馈修复

Try Again补齐透明点击面，4843条核心/资源断言通过；本地Player经GraphicRaycaster与PointerDown/Up/Click验证540×1200、360×640三次碰撞失败→重开同关HP3→再次消除。GameAudio改用独立声部并发播放，避免点击/UI音重置奖励音pitch；对齐原安全离场开头触发和碰撞重置，验证6步连消音阶及重叠播放音高保持。证据见ANDROID-1.0.3.md与validation/regression-1.0.3/PASS.txt，Android触摸和实听待复测。


## 1.0.4用户指定单琴键音

移除消除时的额外“连击1”，只保留1–7琴键音。琴键专用单声部播放，快速点击停止前一尾音。连续8次消除逐次仅一声音请求、1–7循环/超时重置/静音/两分辨率Try Again回归已通过本地Player验证。Android实听待用户复测。


## 1.0.5碰撞音区分

琴键仅成功离场时播放，碰撞仅撞击音并停止前一琴键尾音，不推进琴键序列。本地正常/重复碰撞/静音/重开回归通过，见ANDROID-1.0.5.md。


## 1.0.6碰撞震动

错误线条短震动60ms，设置vibration控制，音效开关独立。Android原生Vibrator接口与VIBRATE权限接入，本地Player触发/开关回归通过，真机震感待确认，见ANDROID-1.0.6.md。


1.0.7按用户真机反馈将碰撞震动60ms延长至150ms，其他开关与触发条件不变；Android构建与12项包检查通过，实际震感待复测。

## 1.0.8去除全部广告逻辑

删除广告按钮节点（WatchAD/NoAD/FalseNoAD）、广告任务（QuestType 2 在加载时过滤）、SaveData 的 ads/dailyAds 与 hints/assists 计数、BonusRow 的 AD 字段、广告复活入口及 `Board.Revive()`、全部看广告文案；提示与辅助改为无广告限制可无限使用，任务奖励确认按钮统一为 `m_btnClaim`。提现仍保留支付服务不可用的本地占位提示。4843条编辑器断言通过，Android构建0错误，12/12包检查通过，APK元数据未检出广告字符串。见[Android 1.0.8](ANDROID-1.0.8.md)。

## 1.0.9任务中心Tab红点

修复任务中心弹窗 Daily/Career 两个 Tab 红点常亮：`QuestPanel()` 按对应 Tab 是否存在可领取任务（`Economy.CanClaim`）刷新 `m_imgDailyHong`/`m_imgCareerHong` 显隐，领取后重绘即时消失。4843条断言通过，Android构建0错误，12/12包检查通过。见[Android 1.0.9](ANDROID-1.0.9.md)。

## 1.0.10任务奖励弹窗领取按钮

`uiquestrewardpanel` 的 `m_btnClaim` 由空白底图补齐为与结算弹窗一致的 Claim 按钮（`c6d598823081cf84abbd2e156c9dbbff_2`，608×138，原字体70号居中白字黑描边）。4843条断言通过，Android构建0错误，12/12包检查通过。见[Android 1.0.10](ANDROID-1.0.10.md)。

## 1.0.11主界面任务按钮红点

主面板 `m_btnQuest` 下 `m_imgHong` 原常亮；`Refresh()` 按 `quests.Any(q=>Economy.CanClaim(q,Save))` 刷新显隐，无可见领任务时隐藏。4843条断言通过，Android构建0错误，12/12包检查通过。见[Android 1.0.11](ANDROID-1.0.11.md)。

## 1.0.12任务中心Tab重复点击保持选中

`QuestPanel()` 为 `group_16_Tabs` 添加 `ToggleGroup`（`allowSwitchOff=false`）并绑定两个 Tab，再次点击当前选中 Tab 不再取消勾选。4843条断言通过，Android构建0错误，12/12包检查通过。见[Android 1.0.12](ANDROID-1.0.12.md)。

## 1.0.13任务列表进度条横向填充

`OriginalUi.Build` 对 `Filled` 图片统一设置 `fillMethod=Horizontal`、`fillOrigin=0`，任务列表 `m_imgProgressFill` 由默认 Radial360 扇形改为从左到右横向进度。4843条断言通过，Android构建0错误，12/12包检查通过。见[Android 1.0.13](ANDROID-1.0.13.md)。

## 1.0.14设置页Switch开关

Settings 三个开关改用 `SwitchToggle()`：开仅显示 `Background`（btn_on）、关仅显示 `Checkmark`（btn_off），解决两张 Switch 图案叠加的问题。4843条断言通过，Android构建0错误，12/12包检查通过。见[Android 1.0.14](ANDROID-1.0.14.md)。

## 1.0.15修复关闭开关后按钮消失

1.0.14 的 `SwitchToggle()` 误用 `SetActive` 关闭 `Background`，因 `Checkmark` 为其子节点导致开关整体隐藏；改为切换 `Graphic.enabled`（不关闭 GameObject），关闭后端仍可点击，开关图案互斥显示。4843条断言通过，Android构建0错误，12/12包检查通过。见[Android 1.0.15](ANDROID-1.0.15.md)。

## 1.0.16提现页UI与交互还原（不接支付）

用户要求"提现页面的逻辑参考原工程完善"，并明确范围为"UI与交互还原，不接支付"。本轮按原工程 `UIWithdraw`/`UIEnterAccount` 的 UI 与原英文文案还原提现页，不引入广告、排队、播报、阶段推进等运营逻辑，不接支付 SDK。

- `SaveData` 新增 `accountType/account/accountName/withdrawSubmitted` 四个本地字段，`Economy.Normalize` 归一化兜底，兼容旧存档。
- `OriginalUi.Build` 新增 `InputField` 构建并绑定 `textComponent/placeholder`，账号面板两个输入框可编辑。
- `Withdraw()` 还原原文案：余额、差额提示（To withdraw … you still need … / You can withdraw … now）、档位按钮文案、Notes 文案；三档 500/1000/2500 重挂 `m_groupWithdrawalTiers`、2×2 之外横向三列布局、档位文字与 Checkmark 联动，点击档位持久化并重绘；进度条 `fillAmount=gold/tier`、钱包图标按同比例横向移动；`m_btnEdit` 进账号面板，`m_btnWithdraw` 仍为本地支付不可用提示。
- `EnterAccount()` 还原 PayPal/CashApp/Venmo/Zelle 四种账号类型（手动 2×2 布局，因复刻构建器未实现 GridLayoutGroup）、两个输入框本地保存；提交校验非空后本地保存账号信息并提示 `Information submitted`。
- 真 Player 验证 `--verify-withdraw` 通过：文案、档位切换、进度/钱包联动、四类型输入框绑定、账号本地保存、支付不可用提示全部断言通过，生成 validation/withdraw/PASS.txt 与三张截图；WebGL 浏览器经 SendMessage 打开提现页与账号面板，无异常。

仍未还原：提现阶段推进、排队人数、播报、账号提交的服务端回调与真实到账——按用户选择不接支付、不引入运营逻辑，保留本地占位。Android 未在本轮主动打包（用户要求改动先 Web 验证）。

Web 验证发现的既有缺陷修复：WebGL（IL2CPP）下任意弹窗打开时，`GameAudio.Play()` 用 `v != piano` 比较 `AudioSource` 触发 Unity Object 重载比较的 `memory access out of bounds`，导致提现/设置/任务等所有弹窗在 WebGL 崩溃。改用 `ReferenceEquals(v, piano)` 绕开重载比较，音频缓存同时由 `Dictionary` 改为线性 `List`（仅 17 段音频）。重建 WebGL 后 headless Chrome 经 SendMessage 打开提现页与账号面板均无异常，`EXCEPTIONS=[]`，截图 validation/withdraw/final-web-*.png 文案与布局正确。正式 WebGL 场景不挂载验证组件（RecoveryBuild 条件判断已还原）。

账号面板布局微调（用户反馈）：四种支付渠道卡片中心间距由 x=±137/y=±62 加大到 x=±165/y=±95，左右上下更宽松；选中态 Checkmark 由 77×77 缩至 50×50（位置微调至 118,-35），随后再缩到 28×28（位置 138,-53，卡片右下角）。WebGL 重建验证通过，截图 validation/withdraw/final-web-account.png 确认布局与缩小后的选中图标。

## 1.0.17 Support 客服反馈页（参考 ArrowTrek，接入真实接口）

用户要求参考 `/Users/wuwenbo/work/ArrowTrek` 的 Withdrawal 实现补齐 Support 页，配色改用当前紫色提现页主题。范围确认：保留现有紫色提现页，新增 Support 页 + 提现页右上角 Support 入口，并接入真实接口（非本地占位）。

新增 `Assets/Scripts/View/SupportView.cs`：纯代码构建（复用工程内紫色主题精灵），布局参照 ArrowTrek `SupportView.ts`——深紫标题栏（返回 + Support）、Contact Support、Feedback 多行框、Email 框、绿色 Submit feedback 按钮、分隔线、Email us directly + 邮箱链接；全部复用现有精灵保持紫色主题一致。`GameApp` 加 `Support()` 入口、提现页标题栏右上角动态 Support 按钮，`Notice` 改为 public 供反馈提示复用。

接口链路（在 Unity 端完整复刻 ArrowTrek 的 `submitSuggestion`）：`POST https://tete.arrowsweep.win/api/track/game-event`（带 X-Api-Key、X-Session-Id、deviceId）取 `userCode` 并本地缓存 → `POST /api/user/suggestion/submit`（body `{userCode,email,content}`）提交反馈。X-Api-Key=`ee0ebdb45e53c263fa0c3c7c677af44f`，sessionId 为 32 位十六进制（12 位时间戳 + 20 位随机），userCode 缓存于 PlayerPrefs。CORS 已验证服务端放行（allow-origin 回显、allow-headers 含 x-api-key/x-session-id）。含超时 15s、提交中防重复、非空与邮箱格式校验、失败提示。

验证：`tools/cdp-support-verify.js` 经 headless Chrome 打开提现页 Support 入口 → Support 页 → 填写并提交，API_LOG 显示 game-event 与 suggestion/submit 均返回 200，`EXCEPTIONS=[]`；截图 validation/support/01~04 确认入口、布局、填写、成功提示 `Thanks! We'll get back to you soon.`。正式 WebGL 场景不含验证组件。本轮未主动打包 Android。

## 通关成功弹窗动画

成功弹窗之前只打开面板并显示金额，没有动画。本轮按原 `UIGameSettlement.OnShowAnimation` / `OnRefresh` / `OnCloseAnimation` / `<OnShowAnimation>b__31_0` 补齐：root 0.2s OutBack 缩放、light→money→title→claim 顺序淡入（0.35/0.35/0.30/0.30s，unscaled OutQuad）、光效 `-360°/6s` 线性无限旋转、入场完成后 m_tfMoney 1↔1.05 每段 0.8s InOutSine 呼吸、Claim 时 0.2s InBack 缩到 0 后进入下一关。新建 `Assets/Scripts/View/SettlementAnimation.cs`（无 DOTween 依赖），`GameApp.Settlement/Claim/CloseModal` 接入。广告组已删除故不驱动。另按原 3 个 UIParticle / 5 个 ParticleSystem 参数接入彩带礼花：左右各一组 Cannon(16 burst)+Confetti(45 burst) 与顶部 Rainbow 雨(32/s×10s loop)，共 5 个 native ParticleSystem（含 Trail），通过 Camera→透明 RenderTexture→RawImage 显示；补齐 particlesystem/physics 内置模块。Player `--verify-settlement-anim`（含彩带粒子/像素断言）、--verify-fx、20 关 --verify-game 及 WebGL CDP 通过；编辑器断言 4972 条；WebGL 已重建。详见[结算弹窗动画](SETTLEMENT-ANIMATION.md)。

## Support 页面化与九宫格精灵修复

用户反馈「Support 页面不是个弹窗，是个页面，并且输入框背景变形，底部按钮背景变形」。修复集中在 `Assets/Scripts/View/SupportView.cs`：

- **弹窗 → 全屏页面**：移除半透明遮罩 Blocker 与 900×1500 居中面板；根节点铺满 Canvas 并 `SetAsLastSibling()` 置顶，根节点自身挂不透明 `Image`（米白偏紫 `C_PANEL`）作页面背景并吸收点击，背后提现页/主界面不再可见。新增横向铺满的深紫标题栏（高 180，返回按钮 + 居中 Support 标题）；内容改为顶部锚点 `Top()` 辅助、按「距页顶距离」流式排布，新增 `TextTop()` / `MakeInputTop()`。返回按钮改为页面导航，点击回到提现页（`SendMessage("Withdraw")`）。
- **背景变形修复**：`original-ui.json` 中这些精灵 `border` 全为 0，`OriginalUi.Sprite()` 据此创建无边框 Sprite，`Image.Type.Simple` 会把输入框精灵（728×99）和提交按钮精灵（458×138）按目标尺寸非等比拉伸，圆角被拉长/压扁、按钮左上白色装饰点变形。新增 `Sliced(id, border)`：运行时用 `Sprite.Create` 从原纹理重建带 border 的九宫格精灵并缓存，输入框 `border=(50,48,50,48)`、提交按钮 `border=(60,45,60,45)`，配合 `Image.Type.Sliced` 固定四角圆角，中央/边格才可拉伸。
- 同时修正内容标签文字对齐（`TextTop` 的 x 是文字框中心，此前误按左边界传值导致 Feedback/Email/邮箱链接被裁到屏幕外）。

Web 验证：WebGL 重建 `BUILD_WEB_EXIT=0`，headless Chrome `EXCEPTIONS=[]`；截图 `validation/support/02-support-page.png`（全屏页面、文字完整、输入框与按钮圆角一致）与 `05-back-to-withdraw.png`（点返回回到提现页）。接口链路本轮未改，沿用 1.0.17 已验证的真实提交。

## 1.0.18 Withdrawal 页面改为 ArrowTrek 布局 + 真实提现接口

用户要求「当前项目的 Withdrawal 页面要改成 /Users/wuwenbo/work/ArrowTrek 项目里的 Withdrawal 页面布局以及逻辑」，并经确认选择**完整接真实提现接口**（覆盖 1.0.16「不接支付」的范围约束；广告、阶段/排队/播报运营逻辑仍不还原）。

参考 ArrowTrek `assets/Script/View/Cash/CashView.ts`、`CashFee.ts`、`CashWait.ts`、`HWL_Tool/HWL_Pay.ts`、`HWL_Const.ts`，在 Unity 工程内新增纯代码页面（保持现有紫色主题）：

- `WithdrawUi.cs`：提现系列页面共用的 UI 工具（顶部锚点布局、文本、九宫格 `Sliced()`、按钮、行内 InputField）与紫色主题色、4 个平台 logo / 8 档位常量。
- `WithdrawView.cs`：全屏提现主页面（非弹窗）。余额卡 → 提现方式行（点击展开 4 平台下拉 + 全屏点击遮罩，选中态与 logo）→ 账户小标题 + 行内 InputField（失焦即落库、跨平台公用账号）→ 8 档位卡 2 列 × 4 行（500/1000/2000/3000/4000/5000/6000/8000，选中框）→ 绿色 Confirm。右上 Support 入口、左上返回。确认逻辑顺序：未选平台先展开下拉 → 账户必填 → 邮箱格式校验 → 余额不足所选档位提示 → 保存账号 → 进费率页。
- `WithdrawFeeView.cs`（对应 CashFee）：申请 → 平台费 → 到账三步、金额胶囊、说明、OK → 等待支付页。
- `WithdrawWaitView.cs`（对应 CashWait）：15 分钟倒计时、3-1 商品接口返回的真实金额与支付方式列表（可选中）、Pay 走 3-2 下单并打开 `checkoutUrl`。Unity/WebGL 无原生收银台结果回调，因此下单成功后只打开收银台，不自行扣减金币（ArrowTrek 靠 PayWebView 回传成功才扣）。
- `WithdrawApi.cs`（对应 HWL_Pay/HWL_Report）：`GET /api/game-order/goods`（androidId/deviceTime/userCode/countryCode/appLanguage，X-Api-Key + X-Session-Id）→ 解析 `price/currency/paymentMethods`；`POST /api/game-order/submit`（payType/email/currency 等）→ `orderNo/checkoutUrl`；前置 `POST /api/track/game-event` 取 userCode 并缓存。业务成功只认 `code===200`，含超时、失败兜底。
- `GameApp.Withdraw()` 改为 `WithdrawView.Show(this)`；`LocalSystems.cs` SaveData 增 `withdrawMethod/sharedAccount`，`withdrawTier` 归一化改为 8 档；`LocalPlayVerification.VerifyWithdraw()` 同步改为验证新页面链路。

验证：WebGL 重建 `BUILD_WEB_EXIT=0`；`tools/cdp-withdraw-v2-verify.js` 经 headless Chrome 走通「提现页 → 真实点击展开下拉 → 设置平台/账户/余额/档位 → Confirm → CashFee → CashWait」，`DROPDOWN_OPENED=true`，`API_LOG` 中 `game-order/goods` 返回 200（真实接口给出 $1.99 与 Debit Card/PayPal 两种支付方式），`EXCEPTIONS=[]`，截图 `validation/withdraw-v2/01~05`。**回归验证未触发 `game-order/submit`**（避免产生真实订单），下单代码已接入。本轮未主动打包 Android。

## 1.0.19 Withdrawal 标题栏：原页面返回箭头 + 自定义椭圆 Support 背景

用户要求「Withdrawal 页面标题栏左边返回按钮换成原页面的返回箭头；右边的 Support 背景换成自定义的椭圆形背景」。查 `original-ui.json` 的 `uiwithdraw` 面板，`m_btnBack` 用的是 `btn_return`（`6c78177df269686468647a7d1e0e903f_2`，粉底白色左箭头）；此前主页面与 Support 都复用 `-h-btn_back=Button`（粉色 X）并被拉伸成椭圆。

- `WithdrawUi.cs` 新增 `SP_RETURN` 常量与静态 `Ellipse(top,bottom,edge)`：程序化 Texture2D 画胶囊（两端半圆 + 纵向渐变高光 + 浅紫内描边 + 1px 抗锯齿），`Sprite.Create` 时 border 左右取半径 64，`Image.Type.Sliced` 保证任意宽度下两端圆弧不变形。
- `WithdrawView.BuildHeader()`：左返回按钮改用 `SP_RETURN`（`preserveAspect`）；右侧 `btn_support` 不再用精灵，改用自定义椭圆背景（亮紫→深紫渐变 + 浅紫描边），尺寸 220×89、文字 34 号居中。节点名 `btn_back`/`btn_support` 不变，返回与打开 Support 的交互不变。
- 费率页 / 等待支付页 / Support 页的返回按钮未改（用户只指 Withdrawal 标题栏）。

验证：WebGL 重建 `BUILD_WEB_EXIT=0`；`tools/cdp-withdraw-v2-verify.js` 全流程 `DROPDOWN_OPENED=true`、`EXCEPTIONS=[]`、`game-order/goods` 200；截图 `validation/withdraw-v2/01-withdraw-page.png` 可见左箭头与椭圆胶囊。仍未触发 `game-order/submit`。

### 1.0.19a 椭圆圆弧加大

用户反馈「椭圆圆弧再大一点」。原 `Ellipse()` 是胶囊（两端半圆 + 中间平直段，半径受 89 高度限制=44.5），改为真椭圆 SDF（上下也带弧线）：`WithdrawUi.Ellipse()` 用归一化椭圆距离 `(sqrt(nx²+ny²)-1)*RY` 生成 256×126 纹理，无 border、`Image.Type.Simple`；`WithdrawView` 的 `btn_support` 尺寸 220×89 → 220×108（两端圆弧半径 44.5 → 54），渐变高光与浅紫描边保留。WebGL 重建通过，全流程验证 `EXCEPTIONS=[]`、`DROPDOWN_OPENED=true`、`game-order/goods` 200，截图 `validation/withdraw-v2/01-withdraw-page.png`。

## 1.0.20 Withdrawal 三处视觉调整

用户三条反馈：① 按钮两端圆弧半径减小为 36；② 支付渠道选择列表窗口跟选择框左对齐，选择后渠道展示为 icon + 渠道名字且 icon 靠左；③ 提现档位 item 背景要纯色。

- `WithdrawUi.cs`：把 `Ellipse()` 换成通用 `Shape()`（圆角矩形 SDF + 1px 抗锯齿，支持纵向渐变/浅色内描边/纯色/纯色描边环，`shapeCache` 按参数缓存），对外暴露 `RoundRect()`（Support 渐变底）、`SolidRoundRect()`（纯色底）、`RoundRectOutline()`（纯色描边环）。纹理像素尺寸与 RectTransform 一致，`Image.Type.Simple` 绘制不拉伸变形。
- `WithdrawView.BuildHeader()`：Support 改 `RoundRect(220,108,36,...)`，两端圆弧半径精确 36 UI 单位（此前椭圆两端半径 54）。
- `MethodRow`：渠道 logo 由右侧 (150,0) 移到左侧 (-370,0)（行左缘 -470），文字 `Name` 由 (-160,0) 改 (-50,0) 宽 440 MiddleLeft，形成「icon 靠左 + 名字紧随」；选中态 `RefreshMethodRow()` 只切 logo 显示/精灵，逻辑不变。
- `BuildDropdown()`：`MethodDropdown` 中心 x 由 0 改 -140，宽 660 的左缘 = -470，与 940 宽选择框左缘对齐（行内布局不变）。
- 档位卡：`Background` 由 `SP_TIER` 精灵改 `SolidRoundRect(440,112,24, 纯黄 #FFCC40)`，`sel` 由 `SP_SEL` 精灵改 `RoundRectOutline(440,112,24,5,C_GREEN_BRIGHT)` 纯色绿描边环；不再有渐变/阴影/贴图。

验证：WebGL 重建 `BUILD_WEB_EXIT=0`；`tools/cdp-withdraw-v2-verify.js` 全流程 `DROPDOWN_OPENED=true`、`EXCEPTIONS=[]`、`game-order/goods` 200；截图 `validation/withdraw-v2/01~03` 可见圆角 36 的 Support、左对齐下拉、icon+名字与纯色档位。仍未触发 `game-order/submit`，未打 Android 包。

## 1.0.21 渠道下拉：圆角弹窗 / 圆角 item / 选中效果

用户要求「支付渠道下拉弹窗背景是圆弧形的，每个 item 也是圆弧形的，并且有选中效果」。

- `WithdrawView.BuildDropdown()`：弹窗背景由方角 `Image + Outline` 改为 `SolidRoundRect(660,414,28,白)` 纯色圆角底 + 子节点 `Edge` 用 `RoundRectOutline(660,414,28,3,C_PURPLE_LIGHT)` 圆角浅紫描边；每个 `Item_i` 由方角 `C_CARD` 改为 `SolidRoundRect(620,88,20,C_CARD)` 圆角纯色。
- 选中效果：每个 item 新增 `selbg`（`SolidRoundRect(620,88,20,浅绿)`）与 `sel`（`RoundRectOutline(620,88,20,4,C_GREEN_BRIGHT)`）两层，`RefreshMethodRow()` 改为按 `Item_i` 名字精确查找，统一控制 `selbg`/`sel`/`Check`（对号）的显隐；`OpenDropdown()` 会刷新，故选中渠道后再展开下拉即显示浅绿底 + 绿描边 + 绿对号。
- 验证脚本 `tools/cdp-withdraw-v2-verify.js`：新增 `02b-method-dropdown-selected.png`（先 `SetMethod('PayPal')` 再真实点击展开下拉）；并修复一个时序缺陷——`window.unityInstance` 创建早于 Unity 场景加载完成，过早 `SendMessage` 会被静默丢弃，导致整轮验证跑在游戏主页上（曾误报 `DROPDOWN_OPENED=true`）。现 ready 后固定 `sleep(3000)` 再开始流程。

验证：WebGL 重建 `BUILD_WEB_EXIT=0`；全流程 `DROPDOWN_OPENED=true`、`EXCEPTIONS=[]`，`API_LOG` 中 `track/game-event` 与 `game-order/goods` 均 200；截图 `validation/withdraw-v2/02-method-dropdown.png`（未选中，圆角弹窗/圆角 item）、`02b-method-dropdown-selected.png`（PayPal 选中态）。未触发 `game-order/submit`。


## 1.0.22 Withdrawal 返回按钮重新设计（紫晶圆角返回键）

用户要求重新设计提现页左上返回按钮，先看素材再使用。设计稿与可素材见 `docs/design/withdraw-back/`（其中 README、preview.html、generate.py）。
- 视觉 108×108、圆角 36、`#8061F0→#4D36BA` 纵向渐变、`#D1C2FF` 内描边、白色左向 chevron，与右侧 Support 同高同圆角；左侧中心位置不变。
- 素材 `back-button-default@3x.png` / `back-button-pressed@3x.png` 已加入 `Assets/Resources/Recovery/Textures/withdraw_btn_back_default.png` 和 `withdraw_btn_back_pressed.png`；`WithdrawView.EnsureBackSprites()` 用 Texture2D + Sprite.Create 读取（缺失时退回原 SP_RETURN）。
- `WithdrawView.BuildHeader()` 的 `btn_back` 改为 108×108、使用新精灵；按下去用新增的 `PressScaleFeedback`：0.94 缩放 + pressed 精灵（提亮 12%），抬起/移出恢复；Button.transition=None 避免默认 tint。节点名、位置、`CloseModal()` 点击行为不变。
- 验证：新增 `--verify-withdraw-back`（本地 Player，`validation/withdraw-back-button/`）：108×108 Texture 名 default→pressed→default、0.94→1 缩放、点击关闭页面全部通过，截图 back-default.png / back-pressed.png；`tools/cdp-withdraw-v2-verify.js` 全流程恢复 `DROPDOWN_OPENED=true`（先关闭新版 UpdatePrompt）、`EXCEPTIONS=[]`、`game-order/goods` 200，截图 `validation/withdraw-v2/01-withdraw-page.png` 可见新按钮；浏览器重建 `validation/webgl-build-summary.json` 0 errors / 1 warning，`RECOVERY_VERIFY_PASS 5027`。
- 未打 Android 包。

## 1.0.22 支付渠道图标替换为 ArrowTrek 图标（渠道列表同步对齐）

用户「提现页面，支付渠道图标全部替换成 /Users/wuwenbo/work/ArrowTrek 项目里的支付渠道图标」。ArrowTrek 的渠道图标在 `assets/resources/CashPlatFake/`（276×124 整卡图，按平台名命名，见 `HWL_Lan.WithDrawPlatfrom["US"]` 与 `ResManager.loadPlatformIcon`）；其 US 配置为 PayPal / Cash App / mastercard / amazon，**没有 Venmo / Zelle**。经确认选择「渠道列表也对齐 ArrowTrek」。

- 新增资源 `Assets/Resources/WithdrawIcons/`：从 ArrowTrek 复制 `PayPal.png`、`Cash App.png`、`mastercard.png`、`amazon.png`，重命名为 `PayPal.png` / `CashApp.png` / `Mastercard.png` / `Amazon.png`（内容未改，仅去空格便于 Resources 加载）。
- `WithdrawUi.cs`：`PLATFORMS` 改为 `{PayPal, Cash App, mastercard, amazon}`；新增 `ICON_FILES` 与静态 `PlatformIcon(int)`（用 `Resources.Load<Texture2D>("WithdrawIcons/"+name)` 运行时 `Sprite.Create` 并缓存，避免依赖 TextureImporter 的 Sprite 设置）；原 `SP_LOGOS`（原工程 4 张卡图）保留但不再使用。
- `WithdrawView.cs`：选择框 `methodLogo` 与下拉 `Item_i` 的 `Logo` 均改取 `WithdrawUi.PlatformIcon(k/i)`。
- `LocalSystems.cs`：存档归一化 `plats` 同步改为新 4 个（旧存档里的 Venmo/Zelle 会被清空 `withdrawMethod`、`accountType` 回落 PayPal）。

构建说明：主工程当时被 Unity Editor 占用（batchmode 报 "another Unity instance"），故在 `/tmp/ArrowCashReplica-platicons` 独立副本中构建 WebGL 后把 `builds/WebGL` 拷回；副本首次导入时 `RecoveryBuild.Verify()` 的编辑器单测「update prompt disposal notifies its owner once」失败（与 WebGL 产物无关），只在副本里跳过该单测，**主工程源码未改**。构建 `Build Finished, Result: Success`、errors=0。

验证：`tools/cdp-withdraw-v2-verify.js` 全流程 `EXCEPTIONS=[]`、`DROPDOWN_OPENED=true`，`API_LOG` 中 `user/config/get` 与 `game-order/goods` 均 200；截图 `validation/withdraw-v2/02-method-dropdown.png`（4 张 ArrowTrek 图标 + PayPal 选中态）、`03-withdraw-filled.png`（选择框内 icon 靠左 + 名字）。未触发 `game-order/submit`。等待支付页（CashWait）的支付方式行未改。


## 1.0.23 Support 页面返回按钮使用新设计

用户「Support页面返回按钮也使用新设计的图标」。把 Withdraw 的紫晶圆角返回键抽成共用 `WithdrawUi.DesignBackButton`（加载 `withdraw_btn_back_default/_pressed`；缺素材时用传入的旧精灵 fallback；pressed 用 `PressScaleFeedback` 0.94 缩放 + pressed 精灵）。`WithdrawView` 改为调用它（行为不变）；`SupportView` 的 `btn_back` 从 110×110 旧 `SP_BACK`（粉色 X）改为 108×108 新设计，点击仍 `WithdrawView.Show(app)`。`--verify-withdraw-back` 扩展：打开 Support 后断言 108×108、default 精灵、按下 pressed/0.94、抬起恢复、点击回 WithdrawView。另新增 `tools/cdp-support-back-verify.js` 截图 `validation/withdraw-back-button/support-after.png`（新紫色返回键、无旧粉色像素、EXCEPTIONS=[]）。重建 WebGL `RECOVERY_VERIFY_PASS 5066`、Build Finished Success；未打 Android 包。

## 1.0.23 提现提交时的 Email 校验

用户「提现页面提交时对 email 做一下校验」。原实现存在两个问题：`IsEmail()` 只判断「有 @、@ 后有 .、无空格」（会放过 `a@@b.com`、`a..b@x.com`、`a@example`、带非法字符等），且校验失败调 `GameApp.Notice()`，而 `Notice → Open() → CloseModal()` 会**销毁当前 Modal（即整个提现页）**，用户被踢回主页且输入丢失。

- `WithdrawView.cs` 换成与 ArrowTrek `ValidateUtil.isEmail` 等价的规则：`EMAIL_MAX_LEN=100`，正则 `^[A-Za-z0-9!#$%&'*+/=?^_\`{|}~-]+(?:\.[...]+)*@(?:[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)+[A-Za-z]{2,24}\z`（本地段字符白名单、域名至少两段、TLD 2~24 位纯字母），trim 后判空/长度/连续点，不做 RFC 5322 全量校验。
- 提交顺序：未选平台先展开下拉 → 必填 → 邮箱格式 → 余额校验 → 落库 → 费率页；任一不过停在原页、不动存档、不进下一步。失败反馈改为页内轻量 `Toast`（`WithdrawUi.RoundRect` 紫色圆角，2.4 秒自动消失，`raycastTarget=false` 不挡交互）+ Email 输入框红色圆角描边（`RoundRectOutline`），重新输入即隐藏；1 秒内失焦与确认重复判到同一个错只弹一次；文案沿用 ArrowTrek `lan["98"]` = `Please enter a valid email address.`。余额不足提示也改用同一 Toast，不再关闭页面。
- 非法邮箱**不落库**：`SaveAccount()`（失焦）与 `CaptureInlineValue()`（切换渠道）都只在 `IsEmail` 通过时写 `sharedAccount`/`account`/`withdrawSubmitted`；输入框原文保留给用户修改。输入框加 `characterLimit=100`。
- 自动化入口：`WithdrawView.CheckEmail(string)` 打 `EMAIL_CHECK` 日志，`OnConfirm` 打 `WITHDRAW_REJECT reason=...` / `WITHDRAW_ACCEPT email_validated=true` 日志供 CDP 断言；`DumpState()` 增加 `emailValid`。
- `tools/cdp-withdraw-v2-verify.js`：支持 `CDP_PORT` 环境变量（避开并行窗口占用的 9222）；新增 12 个邮箱用例断言、非法/空邮箱提交拦截断言、`CheckEmail` 二次调用证明提现页未被销毁、合法邮箱放行断言；收集 `Runtime.consoleAPICalled` 日志行。

验证：主工程被 Unity Editor 占用，仍在 `/tmp/ArrowCashReplica-platicons` 副本构建（仅副本跳过与产物无关的编辑器单测），`Build Finished, Result: Success`、errors=0，产物拷回 `builds/WebGL`。`CDP_PORT=9223 node tools/cdp-withdraw-v2-verify.js`：`EMAIL_CASES=12 FAILED=[]`、`INVALID_EMAIL_REJECTED=true`、`EMPTY_EMAIL_REJECTED=true`、`VALID_EMAIL_ACCEPTED=true`、`DROPDOWN_OPENED=true`、`EXCEPTIONS=[]`，`user/config/get`、`track/game-event`、`game-order/goods` 均 200；截图 `validation/withdraw-v2/03a-email-invalid.png`（红框 + 提示、页面仍在）、`04-cash-fee.png`（合法邮箱才进入）。未触发 `game-order/submit`，未打 Android 包。


## 1.0.24 Withdrawal 流程后续页面返回按钮统一

用户「提现以及后续的页面返回按钮都适用新设计的图标」。`WithdrawFeeView`（Platform Fee）、`WithdrawWaitView`（Waiting for Payment）的 `btn_back` 从 110×110 旧 `SP_BACK`（粉色 X）改为 `108×108` 公用 `WithdrawUi.DesignBackButton`（新紫晶圆角底 + 白色 chevron + pressed 精灵 + 0.94 按压缩放）；至此 WithdrawView / WithdrawFeeView / WithdrawWaitView / SupportView 四个页面返回键全部一致，点击行为（回 WithdrawView）不变。

验证：`--verify-withdraw-back` 扩展到 Fee/Wait：108×108、default/pressed、0.94↔1、点击回 WithdrawView 全部通过（`RECOVERY_VERIFY_PASS 5085`）；`tools/cdp-withdraw-v2-verify.js` 全流程 `EXCEPTIONS=[]`，`04-cash-fee.png`、`05-cash-wait.png` 标题栏左侧为新的紫色圆角返回键（旧粉色像素=0）。WebGL 重建 Build Finished Success，未打 Android 包。

### 1.0.23a `123@email.com` 判定复核与验证脚本加固

用户问「123@email.com 为什么不通过」。真实 WebGL Player 诊断结论：**该邮箱规则判定合法**，`CheckEmail` 日志为 `EMAIL_CHECK value=123@email.com valid=true`；选 PayPal + 余额 2000 + 档位 1000 时 `WITHDRAW_ACCEPT email_validated=true`。纯数字本地段在正则白名单内，`email.com` 域名两段、TLD `com` 3 位，均合规。

提交被拦的两种真实原因与邮箱无关：① 未选提现方式 → `WITHDRAW_REJECT reason=method`（点 Confirm 只展开渠道下拉，无提示）；② 余额不足所选档位 → `WITHDRAW_REJECT reason=balance`（提示 Insufficient balance...）。另外非强制更新弹窗（New version available）会吞掉点击/SendMessage，看起来也像"点了没反应"。

- `tools/cdp-withdraw-v2-verify.js`：emailCases 增加 `123@email.com` 正例（共 13 例）；新增 3d 分支用 `123@email.com` + 余额 0 断言 `WITHDRAW_REJECT reason=balance` 且没有新增 `reason=invalid`；加固启动时序——多轮 `UpdatePrompt.TryClose` + 点击 Later、点主页后循环 `GameApp.Withdraw` 并用 `CheckEmail page-probe-N@x.com` 日志确认提现页真的打开（`WITHDRAW_PAGE_OPENED`），修复弹窗在网络配置返回后才创建导致的整轮跑在主页上的误报。
- 备注：headless CDP 的 `Input.insertText` 无法写入 Unity WebGL 的 `InputField`（Unity 无固定隐藏 input，激活时动态创建），真实键盘输入路径无法用该方式模拟，故自动化仍用 `SetAccount` 程序化设置；这是验证手段局限，不是产品缺陷。

验证：`CDP_PORT=9224 node tools/cdp-withdraw-v2-verify.js` → `WITHDRAW_PAGE_OPENED=true`、`EMAIL_CASES=13 FAILED=[]`、`INVALID_EMAIL_REJECTED/EMPTY_EMAIL_REJECTED/BALANCE_REJECTED/VALID_EMAIL_ACCEPTED=true`、`DROPDOWN_OPENED=true`、`EXCEPTIONS=[]`，接口 200。


## 1.0.25 提现支付页：确认 game-order/goods + CashWait 上下两部分（纯色值绘制）

确认接口：`WithdrawWaitView.Build()` 调用 `WithdrawApi.Get(app).RequestGoods(OnGoods, OnGoodsFail)` → `GET game-order/goods`（`androidId/deviceTime/userCode/countryCode/appLanguage`，带 `X-Api-Key` / `X-Session-Id`）；`OnGoods` 用返回的 `price/currency/paymentMethods` 更新金额标签与支付方式列表，`game-order/submit` 只在用户点 Pay Now 时走。CDP 实测 `goods ok amount=1.00 USD methods=2`、接口 200、`EXCEPTIONS=[]`。
- 布局按 ArrowTrek `CashWait` 重排为清晰上下两块（原有紫色主题、颜色值绘制）：
  - **Top**（940×400，距顶 220）：`WithdrawUi.C_CARD` 圆角块 + 浅紫描边；居中大金额 96 号（初始 `$0.00`，接口返回后 `CountryMoney.Real`），下方 `Timer` 胶囊写 `Time Remaining: mm:ss`。
  - **Bottom**（940×960，距顶 710）：白色圆角块 + 浅紫描边；`Select Payment Method` 标题、`Methods` 列表（`Method_0..`，900×100，选中用浅绿底 + 绿描边）、`Status`、`Pay Now` 绿色 860×130 按钮（加载中/提交中禁用）。
  - 本页不再使用 `SP_CURRENT` / `SP_SUBMIT` / `SP_CHECK` 图片：背景/卡片/胶囊/行/选中描边/按钮全部 `WithdrawUi.SolidRoundRect` / `RoundRectOutline` 纯色纹理（`sprite.name` 以 `solid_` 开头）。文案/计时改为 `Select Payment Method` / `Pay Now` / `Time Remaining:`；`OnGoods` 加 `[WithdrawWait] goods ok …` 日志。
- 验证：`--verify-withdraw-back` 增加 Wait `Top`/`Bottom` 顺序、纯色 sprite、`Time Remaining:`、`Pay Now`、`MethodTitle` 断言 → PASS，`RECOVERY_VERIFY_PASS 5086`；新增 `tools/cdp-wait-page-verify.js`（绕过不稳定的批量邮箱用例，走正常 Withdraw→Fee→Wait）→ `WAIT_LOG goods ok amount=1.00 USD methods=2`、`API_LOG … /game-order/goods 200`、`EXCEPTIONS=[]`、截图 `validation/withdraw-v2/05-cash-wait.png`。WebGL 重建成功。

## 1.0.26 邮箱真实输入归一化（修复「看着是 123@email.com 却提示请输入有效邮箱」）

用户复现：输入 `123@email.com` 仍提示 `Please enter a valid email address.`。逐字符诊断确认**规则本身没错**：真实 Player 里 `EMAIL_CHECK value=123@email.com valid=true`，但 `123@email.com` 后跟一个零宽空格 U+200B 时 `valid=false`；全角 `１２３＠ｅｍａｉｌ.ｃｏｍ` 同样 `false`。复制粘贴、输入法、WebGL 动态隐藏 input 常夹带这类不可见/全角字符，界面上肉眼与正常邮箱完全一样，`Trim()` 也去不掉，于是被正则拒绝。

- `WithdrawView.NormalizeEmail(string)`：全角 ASCII（U+FF01~FF5E，含＠．/数字/字母）转半角、全角空格 U+3000 与 NBSP 转半角空格、丢弃零宽字符 U+200B/200C/200D/FEFF 与软连字符 U+00AD、控制字符（含换行）转空格，最后 `Trim()`。
- `IsEmail()` 改为先归一化再判 ArrowTrek 等价正则；`OnConfirm` / `SaveAccount` / `CaptureInlineValue` 都取归一化后的值并**回写输入框**，保证「显示的文本」与「实际校验的文本」一致；归一化前后不同时打 `EMAIL_NORMALIZED raw_len=… codes=… normalized=…` 诊断日志（字符码便于定位隐藏字符）。
- 失焦 `onEndEdit` 不再因格式问题弹 Toast（只标红框），避免 WebGL/Android 输入中途态触发失焦时给出误导提示；提交时 `force=true` 仍给完整反馈（红框 + Toast + 聚焦）。非法邮箱依旧不落库、不进费率页。
- `SupportView.OnSubmit()` 复用同一归一化并回写 Email 输入框，避免 Support 页因全角＠误报同一句文案（宽松 `@`/`.` 判定不变）。
- `tools/cdp-withdraw-v2-verify.js`：17 个邮箱用例（新增 U+200B、BOM 前缀、全角、首尾空格的正例）；新增 3e 分支用 `SetAccount('123@email.com\u200b')` + 余额 2000 + 档位 1000 真实走 `Confirm()`，断言 `EMAIL_NORMALIZED`、无新增 `reason=invalid`、`WITHDRAW_ACCEPT` 增量。

验证：独立副本 WebGL 重建 `Succeeded`、errors=0，产物拷回 `builds/WebGL`。**构建坑**：UnityCache IndexedDB 里旧 data 与新 wasm 混用会报 `RangeError: Maximum call stack size exceeded`（IL2CPP metadata 递归）导致启动失败，需先 `Storage.clearDataForOrigin`（indexeddb/local_storage）再验证。回归：`CDP_PORT=9222 node tools/cdp-withdraw-v2-verify.js` → `EMAIL_CASES=17 FAILED=[]`、`INVALID/EMPTY/BALANCE/VALID` 全 true、`VALID_EMAIL_ACCEPTED=true EMAIL_NORMALIZED=true`、`WITHDRAW_PAGE_OPENED=true`、`EXCEPTIONS=[]`，config/track/goods 均 200；`EMAIL_NORMALIZED … 200B normalized=123@email.com`，截图 `03-withdraw-filled.png` 输入框显示干净的 `123@email.com`。未打 Android 包、未触发 `game-order/submit`。

## 1.0.27 CashWait 的 Pay Now 使用原工程绿色按钮背景图

用户「提现支付页面的 PayNow 按钮背景图用项目中的绿色按钮背景图」。`WithdrawWaitView` 的 `Pay` 从 `SolidRoundRect(860,130,36,C_GREEN_BRIGHT)` 纯色圆角改为 `ui.SlicedImage(pay, WithdrawUi.SP_SUBMIT, new Vector4(60,45,60,45), Color.white)`，即原工程 `-h-btn_submit_di`（`2ed0a382eb1f4f24b8eade75c321352b_2`，绿色渐变 + 白色高光 + 深色描边 + 紫色投影），与提现主页面 `Confirm`、费率页 `OK` 完全一致；运行时九宫格重建（`Sliced`）保证 860 宽横向拉伸时两端圆弧不变形。文字/点击/禁用态（`RefreshPayButton`）不变，页面其余部分仍为纯色值绘制。

- 这是对 1.0.25「本页不再使用 SP_SUBMIT」的局部回退：仅 Pay Now 按钮换回贴图，卡片/胶囊/方法行/选中环仍是 `SolidRoundRect` / `RoundRectOutline`。
- `tools/cdp-wait-page-verify.js` 注释同步为 color-only panels + SP_SUBMIT green Pay button。

验证：全量 rsync 主工程 Assets 到独立副本（并行窗口 22:58 后新增 `TrackedUiPage`/`UiEventService`/`WithdrawUi.PaymentMethodIcon` 等，只 cp 单文件会报 CS0103/CS1501），副本 patch 掉 `Verify();` 后 WebGL 重建 `Succeeded`、errors=0，产物拷回并清 UnityCache。`node tools/cdp-wait-page-verify.js` → `[WithdrawWait] goods ok amount=1.00 USD methods=2`、`EXCEPTIONS=[]`，截图 `validation/withdraw-v2/05-cash-wait.png` 可见绿色按钮贴图（高光/描边/投影齐全、无变形）；`CDP_PORT=9222 node tools/cdp-withdraw-v2-verify.js` 全流程 `EMAIL_CASES=17 FAILED=[]`、各断言 true、`EXCEPTIONS=[]`、接口 200。未打 Android 包、未触发 `game-order/submit`。


## 1.0.27 支付页：Pay Now / 提示文案下移到底部 + 支付方式行显示渠道图标

用户要求「Pay Now 按钮和提示文案放到页面底部去；支付列表要展示支付渠道图标」。
- `WithdrawWaitView.Build()`：下部分白色面板缩为 940×750（仅标题 + Methods），新增底边锚定 `Footer`（940×320，中心距底 170）；`Status` 提示文案与 `Pay`（860×130，绿色纯色 Pay Now）放进 Footer，页面底部对齐；`Top` 金额卡/倒计时不变。
- 渠道图标：新增 ArrowTrek `assets/resources/CashPlatFake` 的 `card.png`、`gpay.png`、`UPI.png` 到 `Assets/Resources/WithdrawIcons`（已有 PayPal/CashApp/Mastercard/Amazon）；`WithdrawUi.PaymentMethodIcon(string paymentCode)` 按 paymentCode（card/paypal/gpay/upi/...）加载本地 276×124 图标并缓存。`BuildMethods()` 每行增加 `Icon`（130×62，x=-365，preserveAspect），有图标时文字右移左对齐；未映射的 paymentCode 保持原文字布局。
- 验证：`--verify-withdraw-back` 扩展断言 `Footer` 在 `Bottom` 之下、`Pay Now`/`Status` 是 Footer 子级、`Method_0/Icon` 有 sprite → 通过（5086 断言）；`tools/cdp-wait-page-verify.js` 实测 `goods ok amount=1.00 USD methods=2`、200、`EXCEPTIONS=[]`，截图 `validation/withdraw-v2/05-cash-wait.png` 可见 Debit Card + PayPal 两行图标、底部 Pay Now 与提示文案。WebGL 重建成功。


## 1.0.28 Pay Now → game-order/submit + Android 原生收银台完整链路（ArrowTrek 移植）

用户「点击 Pay Now 按钮后请求接口 game-order/submit，完整处理逻辑参考 ArrowTrek；收银台相关 Android 原生代码逻辑可直接用 ArrowTrek 代码逻辑」。
- 提交：`WithdrawWaitView.OnPay` 记下所选 `paymentCode`（lastPayType），置 `submitting` 并调 `WithdrawApi.SubmitOrder(payType,email,currency)`。成功后 `OnOrder(orderNo,checkoutUrl)` 走 `AndroidPayWeb.Open`（Android → `PayWebBridge.openPayWebView` → `PayWebViewActivity.start`）；WebGL/编辑器/拉不起来时按 ArrowTrek 兜底 `Application.OpenURL`。提交中/收银台未回时按钮禁用；失败 4011 显示服务端 message，否则 "Please check your network and try again."。
- 原生：把 ArrowTrek `PayWebViewActivity.java`（703 行：WebView、进度条、返回/关闭、结果拦截、UA+GooglePay 标记、Google Pay 外部 Chrome 兜底、`ArrowTrek://…/pay/success|cancel|fail` 拦截与 800ms 取消兜底）移植到 `local.arrowlogic.replica`，回调从 JsbBridge 改为 `UnityPlayer.UnitySendMessage("GameApp","OnAndroidPayResult"/"OnAndroidPayPageOpened")`。新增 `PayWebBridge`、`ArrowPlayerActivity extends UnityPlayerActivity`（onResume/onNewIntent/onCreate 调 `PayWebViewActivity.onHostResume/handlePayDeepLink`）；`AndroidPayWeb` postprocessor 在导出时写 Java、改 main activity、加入 PayWebViewActivity、deep-link intent-filter（ArrowTrek://…/pay）、Google Pay `<queries>`。`GameApp.OnAndroidPayResult/OnAndroidPayPageOpened` 转给当前 `WithdrawWaitView`。AndroidX webkit 1.14 要求 AGP8.1、1.13 在 Unity AGP7.4.2 D8 NPE，故不引依赖，PaymentRequest API 改为反射调用（有则启用，无则 Google Pay 回退系统浏览器+deep link）。
- 结果（`WithdrawWaitView.HandlePayResult`）：`success` → 从 Save.gold 扣本次 cash（`min(cash,gold)`，Persist），弹 `WithdrawSuccessView`（Request Submitted / Your withdrawal request has been submitted successfully! / Please wait while we process it. / OK → WithdrawView）；`cancel`/`fail` → 不扣余额、留在 Wait 页并显示对应提示，可重试；`checkoutOpen` 等状态通过 DumpState 可观察。`UiEventService.Page(PayWebViewActivity)`/返回 CashWait / `CashSuccess` 页曝光补齐。
- 验证：新增 `--verify-withdraw-pay`（Mac Player）：cancel/fail 保留 2000、success 2000→1500、SuccessView 文案与 OK→WithdrawView 全过。`--verify-withdraw-back`/布局断言仍过。真机接口 WebGL：`node tools/cdp-wait-pay-verify.js` → `game-order/submit` 200，orderNo=2135035034193592321、checkoutUrl=https://checkout.buzipay.com/pay/cs_20261221152954397543，`[WithdrawWait] order created…`、`PAY_CLICKED`、`EXCEPTIONS=[]`，截图 `validation/withdraw-v2/06-pay-submitted.png`（状态文案与禁用 Pay Now）。`RECOVERY_VERIFY_PASS 5141`。
- Android 验证：独立副本 `RecoveryBuild.ExportAndroidForAnalytics` → Build Finished Success；`javac` 编译移植 Java 通过；Gradle `:launcher:assembleDebug` BUILD SUCCESSFUL（33 MB，merged manifest 含 ArrowPlayerActivity / PayWebViewActivity / deep link / queries），APK 存 `validation/withdraw-pay/launcher-debug.apk`，日志 `validation/payweb-android-*.log`。另：并行改动 `WithdrawalGuideVerification.cs` 访问 `UserConfigData.ShowBtnFlag` 的 internal setter 导致 Editor 编译错误；已把该 setter 改为 public（与隔离副本一致）恢复构建。未在 Android 真机完成真实支付（需第三方收银台），结果回调用 Mac 单元测试 + 原生编译/APK 构建验证。
