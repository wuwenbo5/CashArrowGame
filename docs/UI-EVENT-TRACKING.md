# 按钮点击与页面曝光

参考 ArrowTrek `HWL_Report.ts`、`GameTrackContext.ts`、`TouchButton.ts`、`UiPageHelper.ts` 和对应 Cash 页面。Unity 入口为 `UiEventService`，参数与排队规则位于 `UiTracking.cs`，页面和按钮绑定位于 `TrackedUiPage.cs`、`WithdrawUi.cs` 及各页面。

## 请求与公共参数

两个接口均使用 JSON POST：`{ApiEnvironment.BaseUrl}track/button-click`、`{ApiEnvironment.BaseUrl}track/page-exposure`。

请求头为 `Content-Type: application/json`、既有 track/pay 的 `X-Api-Key`、本次启动共享32位 `X-Session-Id`；超时5秒。成功须同时满足 HTTP200 和数值业务 `code:200`。不在应用日志中输出完整请求、设备标识、账号或输入框内容。

| 参数 | 类型与规则 |
| --- | --- |
| androidId / androidImei | String，最多64字符，至少一项；Android使用系统ANDROID_ID，androidImei沿用参考项目的Adjust adid口径，并非真实IMEI |
| deviceTime | 整数，交互发生时的Unix毫秒 |
| userCode | 服务端下发的String，最多16字符，不自行生成 |
| gaid | 可用时传String，最多64字符；不为每个UI事件额外等待 |
| mSource / mAccountId / mPlanId | 可用时传，最多128字符；读取原生归因快照，整组同源，不逐字段拼凑不同SDK |
| currentLevel | 已进入游戏且关数有效时传当前真实关数 |
| currentCoin | 游戏存档原始余额，四舍五入至两位小数，不乘国家展示倍率 |
| currentRemainingTime | 仅存在真实关卡计时、且不在提现支付流程时传整数秒。当前箭头玩法没有关卡倒计时，因此省略，不能用支付页15分钟或提现任务时长代替 |

不会把首页登记专用的 `adId`、`accountId`、`countryCode`、`appLanguage`、`extra` 混入这两个请求。

首批UI事件等待本次首页登记结束，随后读取其最新userCode；与原有首页服务合并同一次请求，不另发一条`track/game-event`。首页失败但有同环境成功缓存时继续使用缓存；没有有效userCode或设备标识时丢弃本条UI上报，不发送缺必填参数的请求。提现和客服自身的userCode获取方式保留。非Android预览的首次UI事件也会通过该依赖启动共享首页登记；QA验证模式不发送真实请求。

## 按钮点击

额外参数为 `pageCode` 和 `buttonCode`，均最多100字符。统一生成 `pageCode_英文标签`，已经带相同前缀时不重复添加，例如：

```json
{
  "androidId": "example-android-id",
  "deviceTime": 1700000000000,
  "userCode": "server-user",
  "pageCode": "CashView",
  "buttonCode": "CashView_Confirm",
  "currentCoin": 650.25,
  "currentLevel": 7
}
```

上例仅为参数示例，不是真实设备数据。点击所属页面、英文标签、余额和关数在业务回调前保存；回调换页或销毁按钮后仍归属于原页面。只有回调成功处理才上报，按钮禁用、校验拦截、缩放已到边界、支付页正在下单或已打开收银台时不误报成功点击。同一按钮1秒内重复触发只处理一次。

| 当前入口 | 上报编码 / 行为 |
| --- | --- |
| 首页提现 | GameScene_Withdraw |
| 首页缩放 | GameScene_Zoom In / GameScene_Zoom Out |
| 提现页返回、客服入口、有效确认 | CashView_Back / CashView_Support / CashView_Confirm |
| 提现确认时邮箱为空或无效 | CashView_Email，只记录字段名，不上传内容；不再记录成功Confirm |
| 平台费返回、确认 | CashFee_Back / CashFee_OK |
| 支付等待页返回、实际切换支付方式、发起支付 | CashWait_Back / CashWait_支付方式code / CashWait_Pay Now |
| 更新提示 | UpdatePrompt_Update & Play / UpdatePrompt_Later |

按参考工程排除以下页面的按钮：SettingView、ThemeView、PriceView、DebugView、SurpriseView、SupportView、ReviveView、WinView、UI_RenWu、GameShellView、WebGameView。首页设置、任务、提示/辅助、结算领奖、提现档位/下拉/账号编辑等明确关闭上报的入口也不产生按钮事件。页面曝光不受这些按钮排除规则影响。

## 页面曝光

参数为 `pageCode`，可选 `fromSource`（最多100字符）与数值 `type`（1=展示，2=离开）。默认展示不传type，由服务端处理；不为所有页面自动添加离开事件。Toast轻提示跳过。

| 页面 | pageCode | 来源与type |
| --- | --- | --- |
| 游戏主界面 | GameScene | 首次构建完成后曝光；切关卡不重复曝光 |
| 设置、任务、任务奖励 | SettingView / UI_RenWu / PriceView | 显示时曝光 |
| 关卡结算、失败 | SuccessView / ReviveView | 显示时曝光 |
| 提现 | CashView | 来源为实际前一页面，首页进入为GameScene，返回可为CashFee/CashWait/SupportView |
| 平台费 | CashFee | fromSource=CashView |
| 支付等待页首次进入 | CashWait | 按参考工程fromSource=CashView，type=1 |
| 客服 | SupportView | 显示时曝光，按钮仍按参考排除 |
| 更新提示 | UpdatePrompt | 普通更新与强制更新提示均记录展示 |
| 打开有效收银台URL | PayWebViewActivity | fromSource=CashWait |
| 收银台实际切走后返回 | CashWait | fromSource=PayWebViewActivity，type=1；pause/focus两种系统回调去重为一次 |

页面逻辑编码与Unity对象名称分开，不把`WithdrawView`、`ModalBlocker`等实现名称发给服务端。通过新实例返回提现页会记录新的展示，符合页面重新显示的含义。

## 传输与验证

服务独立于页面对象持久存在，页面关闭不取消已接受的事件。内存队列最多256条，按接受顺序依次发送；后台暂停启动新请求，恢复后继续。失败不自动重发点击或曝光，避免重复计数；异常不会改写业务回调的结果。临时用户码等待不会阻塞游戏操作。

`UiTrackingVerification` 校验字段、长度、JSON类型、来源/type、归因、缺失userCode、真实关卡状态、无计时器省略、排队与去重、业务失败、页面销毁后的点击归属、禁用/拒绝点击、收银台返回、共享请求头。传输测试只构造UnityWebRequest并检查参数，不向真实服务器发送测试事件。

最新构建与验证结果见 `validation/ui-tracking-results.json`。Android设备上的真实接收与服务端入库需要另行联调；本次不安装APK，不提交真实支付或反馈，也不产生模拟用户的线上统计事件。WebGL预览未重建。

### 本次验证结果

- 核心与资源断言5129条通过，其中本次新增43条；原有SDK归因JVM测试6项通过。
- Android导出成功（0 errors / 16 warnings），生成工程debug和release均构建成功。最终APK均通过签名验证，检查到新的UI事件服务、参数规则、派发队列、页面/按钮组件和首页登记等待方法已打包。
- 记录：`validation/export-android-ui-tracking.log`、`validation/ui-tracking-android-build.log`、`validation/ui-tracking-core-tests.txt`、`validation/ui-tracking-results.json`。
- 构建前工程备份位于`validation/ui-tracking-generated-project.json`记录的位置；本次构建源码快照见`validation/ui-tracking-source-manifest.json`。构建结束后其他工作仍在修改支付页外观及Android收银台回调；这些同期改动保留在工作区，未覆盖，也不属于本次APK验证快照。独立事件服务、参数规则与本次已验证版本一致。
- 测试APK：`output/1.0.15/ArrowLogic-1.0.15-ui-tracking-debug.apk`；正式环境配置验证APK：`output/1.0.15/ArrowLogic-1.0.15-ui-tracking-release-validation.apk`。后者沿用生成工程调试签名，不能作为商店发布包。
- 未安装或运行APK，未向线上接口发送测试统计，未验证服务端入库；现有WebGL预览未重建。
