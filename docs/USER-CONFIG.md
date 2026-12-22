# user/config/get 启动配置

参考 ArrowTrek `HWL_UserConfig.ts`、`HWL_Http.ts`、`GameScene.ts` 与 `UpdatePrompt.ts`。

## 请求顺序

```text
协议已同意 → 国家配置初始化
  ├─ getCity 成功返回 / 有成功缓存 → 立即启动 POST user/config/get
  └─ getCity 失败且无成功缓存 → 游戏继续，前台退避后补拉 getCity，再请求 user/config/get
```

配置请求在 Country 的启动完成回调中发起，先于主界面构建；不等待配置响应再进入游戏。传输工厂在首轮 Attempt 的同一调用链内调用 SendWebRequest，避免多包一层子协程延迟到主界面创建之后。

每次新的启动会话重新请求，不读写启动配置或 Adjust Token 的磁盘缓存。同一会话去重；国家有永久成功缓存时，直接用它启动配置请求，不重复调用 getCity。设备地区兜底不视为原生端的成功国家结果。WebGL 沿用参考预览规则，跳过 getCity 网络请求后用 US 请求本接口；独立玩法 QA 跳过真实网络并保持测试入口可用。

## 请求内容

```text
POST {ApiEnvironment.BaseUrl}user/config/get
Content-Type: application/json
X-Api-Key: 与当前 track/pay 接口相同的客户端 key
X-Session-Id: 每次启动生成，重试复用
Cache-Control: no-cache, no-store, max-age=0
Pragma: no-cache

{ "appVersion": "本机版本名称", "countryCode": "getCity成功国家码", "appLanguage": "当前设备系统语言" }
```

Android 优先读取 PackageInfo.versionName，其余平台使用 Application.version；接口 currentVersion 只用于配置和展示，不修改本机版本。appLanguage 使用当前系统语言，不拿 getCity 缓存语言代替。超时5秒。

参考工程当前 X_API_KEY_TRACK_PAY 是 Base64 编码，解码后与 Unity 既有 WithdrawApi.API_KEY 一致，由 ApiCredentials 统一读取并配置请求头，不重复解码。日志不输出 key、Token 或完整配置原文。

## 默认值与消费

| 字段 | 默认值 | 行为 |
| --- | --- | --- |
| currentVersion | 本机版本 | 仅保存展示 |
| versionMatch | true | false 时普通更新提示 |
| forceUpdate | false | true 时强更，优先于 versionMatch |
| whetherRetain | true | RetentionEnabled 统一读取入口 |
| showBtnFlag | false | 只有明确 true 才显示首页提现按钮与气泡 |
| adjustToken | 空串 | 仅保存在本次会话内存 |

仅接受 HTTP200、业务 code200 且 data 为对象的响应。布尔字段必须确实是 Boolean，字符串 "false"、数字0、null 均不作为有效布尔配置。缺失字段使用默认值。

成功或重试后的配置变化会通知 GameApp：更新首页提现入口和气泡；普通更新可 Later 或返回键关闭，同一会话只提示一次；新的强更配置可以覆盖已关闭的普通更新提示，或将当前普通提示升级为强更。强更保留输入遮罩、禁用 Later/返回关闭，打开商店后仍保留遮罩。只在用户点击 Update & Play 后打开当前应用的 Google Play 页面，不接受服务端任意跳转 URL。

开关只限制首页新入口，已进入的提现、客服、平台费或支付等待页的返回导航保留。更新提示与业务弹窗分离，业务页 CloseModal 不会绕过强更。

Android现已安装 Adjust 5.8.1；GameApp 在 Begin 前将 InitializeAdjust 委托绑定到原生 SDK 桥，按本次 Token 初始化并异步确认，见 [Android SDK 接入](ANDROID-ANALYTICS.md)。Android 缺失/非法12位字母数字 Token 时继续重拉配置；已收到合法 Token、初始化委托尚未确认时只重试初始化，不重复获取配置。whetherRetain 提供统一 getter，当前工程尚无原生支付返回挽留弹窗。

## 失败与重试

首次失败维持默认开关；已有成功配置时，后续失败保留已有值。前台采用2、4、8、16、30秒基础退避，叠加0.8–1.2抖动；后台取消待重试，回到前台可立即重试，不并发重复请求。失败的 getCity 不会被设备兜底国家码冒充，下一轮先重试国家接口。

## 验证

`UserConfigVerification` 覆盖首轮调用顺序、同会话去重、每次启动重新请求、请求头/参数、严格布尔解析、默认值、版本不被覆盖、国家失败门控、前后台退避、Token 与 SDK 委托重试、更新提示关闭/强更升级、提现入口开关。HTTP 请求头测试只构建并释放 UnityWebRequest，不发送请求；弹窗商店动作使用测试回调，不打开商店。

### 本次执行结果

- 核心与资源断言共5066条通过（本接口新增39条），记录：`validation/user-config-core-tests.txt`、`validation/verify-user-config.log`。
- Android Player 脚本条件编译通过，输出2个程序集；未生成APK、未做Android真机测试。记录：`validation/compile-user-config-android.log`。
- Unity WebGL构建成功，0 errors / 1 warning，已发布至本地8099预览。记录：`validation/build-webgl-user-config.log`、`validation/user-config-webgl-build-summary.json`。
- 内置浏览器使用Web预览国家规则成功取得配置：显示服务端版本1.0.4的普通更新提示，首页提现按钮与气泡均可见；点击Later后提示关闭，第一关及引导正常显示。浏览器控制台无warning/error，未点击商店或提交提现。
- 原生同序请求的独立网络探测中，getCity返回HTTP403，因此按门控规则没有继续请求user/config/get。Web成功不代表原生getCity→config真实链路已验证；该链路的顺序与失败补拉使用隔离测试覆盖。记录：`validation/user-config-live-chain.json`。
- 此处记录的是启动配置接入当时的验证。后续已完成 Android Adjust SDK 接入，最新结果见 [Android SDK 接入](ANDROID-ANALYTICS.md)；whetherRetain已解析并暴露，原生支付返回挽留弹窗未包含在当前工程中。

后续已实现支付失败返回CashWait的挽留弹窗，whetherRetain控制即时生效；具体行为、文案和验证见[支付失败挽留](PAYMENT-RETENTION.md)。上文“尚无挽留弹窗”为早期接入时的历史状态。
