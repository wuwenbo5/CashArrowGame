# Android 热力引擎、Adjust 与首页曝光

SDK 接入同时保存在 Unity 源工程与生成工程 `builds/AndroidGradle`。`Assets/Editor/AndroidAnalytics.cs` 在每次 Android 导出时同步 Java 桥接、依赖、官方 Maven 仓库、权限和混淆保留规则，重新导出不会丢失接入。

## 初始化

1. 游戏协议通过后，`GameApp.StartGameplay` 调用原生桥的 `begin`，初始化热力引擎并异步预热 GAID。未通过协议不会显式启动 SDK 或读取广告 ID。
2. 国家初始化结束后仍先立即请求 `user/config/get`。`adjustToken` 只用本次远程响应，不落盘、不使用本地固定兜底。
3. `UserConfigService.InitializeAdjust` 已绑定 JNI 桥。原生在 Android 主线程幂等初始化 Adjust，异步完成由现有重试流程确认。
4. Adjust 在 `initSdk` 前安装归因变化监听，初始化后查询当前归因，保留晚到回调。5.8.1 SDK 的生命周期 Provider 管理前后台，不重复手工调用 onResume/onPause。

| 项目 | debug | release |
| --- | --- | --- |
| 热力引擎 | 1.3.5 海外版，沿用 ArrowTrek 测试 AppKey | 1.3.5 海外版，沿用 ArrowTrek 正式 AppKey |
| Adjust | 5.8.1，Sandbox | 5.8.1，Production |
| Adjust App Token | 本次配置接口下发 | 本次配置接口下发 |
| API | 当前 Gradle debug BaseUrl | 当前 Gradle release BaseUrl |

AppKey 配置位于 `Assets/Editor/Android/Analytics.gradle`，导出后为 `unityLibrary/arrow-analytics.gradle`。用户已确认沿用 ArrowTrek 的两套热力 AppKey。引入 Install Referrer 和 Google Advertising ID 依赖，排除参考工程相同的 Huawei/Honor 标识依赖；不添加 READ_PHONE_STATE 权限，不读取真实 IMEI。

## 归因字段

`AttributionState` 处理热力 UA/RE 回调、Adjust 主动回调和即时查询结果。清洗空值、自然量标记，支持内嵌 JSON、URL 编码的 referrer 与查询串，计划优先取 ID 再取名称。每次有效归因整组替换，并持久保存供下次启动读取；未知、自然量或失败结果不会清除已有付费计划，缺计划的新结果不会冲掉已有完整计划。

| 上报字段 | 热力引擎 | Adjust |
| --- | --- | --- |
| mSource | channel_name / channel_id 等 | network |
| mAccountId | account_id 等 | 不提供，清空上一 SDK 的账号字段 |
| mPlanId / planId | adplan_id / adplan_name 等 | campaign 或 referrer 中的 campaign_id |

这些媒体账号字段与 `accountId` 不同：`accountId` 优先使用热力 distinctId / visitorId，缺失时用本机持久账号标识。`androidId` 使用系统 ANDROID_ID，`androidImei` 沿用参考接口口径使用 Adjust adid，并非真实 IMEI；`adId` 也是 Adjust adid；`gaid` 为 Google Advertising ID，限制广告跟踪、全零或读取失败时省略。

## track/game-event

```text
POST {ApiEnvironment.BaseUrl}track/game-event
Content-Type: application/json
X-Api-Key: 与现有 track/pay 一致
X-Session-Id: 本次启动统一32位会话ID
```

游戏显示与上报等待分离。依照本次“处理归因后上报”的要求，首页曝光最多等待20秒取得两个 SDK 的查询结论，随后为 GAID 额外最多等待600毫秒；后台暂不发起请求，回到前台重新读取最新快照。请求超时5秒。SDK 永不响应或配置接口失败时，超时后只发送现有字段，不虚构付费或自然量结论。这个有界等待是针对本次要求的调整；ArrowTrek 当前首页曝光实现不为归因等待。

请求包含 `androidId` / `androidImei`、Unix毫秒 `deviceTime`、`adId`、`accountId`、国家、语言、可用的 `gaid`、归因三字段和结构化 `extra`。`extra` 为 Android版本、品牌、型号、RAM/ROM总容量，最多4096字符。缺失的可选字段省略，首次登记不自造 userCode。

与 ArrowTrek 一样，每次进程启动最多一次首页请求，成功/失败都不在同次启动重发。服务独立于游戏场景持久存在，重进场景、关卡切换、晚到归因和提现/客服入口不能重复登记。晚到归因继续更新本地同源字段，供下次启动使用，不再补发首页曝光。

只有 HTTP200、业务 code200 且有效 `data.userCode` 才写缓存；已有缓存也会进行本次首页登记，并带上原 userCode。userCode 按 BaseUrl 隔离，避免 Unity 两个变体使用相同包名时混用测试和正式用户码；历史未区分环境的缓存不迁入新环境。提现与客服复用同一次登记结果，不另发 game-event。

应用日志不记录 Token、完整原始归因或设备标识。原生桥只提供快照，不在 SDK 回调内直接发业务 HTTP。WebGL 不加载 Android SDK，首页自动上报仅启用于 Android；独立玩法 QA 不启动 SDK、不发真实首页曝光。

## 构建与验证

生成工程保留原有 Android Studio 配置、Gradle wrapper、根 Gradle 配置；修改前备份位置记录在 `validation/analytics-generated-project.json`。

最终执行结果见 `validation/analytics-results.json`。SDK 的真实安装归因、后台报表和服务器 userCode 需要 Android 设备与对应投放链接验证；编译/隔离测试不能证明真实投放归因成功。当前没有安装或运行 APK，也未提交支付、反馈或任何真实设备归因数据。生成工程原有 release 签名仍为调试签名，只用于构建验证。

### 执行结果

- Unity核心与资源断言5086条通过，本接入新增20条；记录：`validation/analytics-core-tests.txt`。
- 归因JVM测试6项通过，零失败；两个变体的SDK Java编译通过。记录：`validation/analytics-attribution-tests.xml`、`validation/analytics-native-gradle.log`。
- Android导出成功，0 errors / 16 warnings；最终debug/release组装均成功。记录：`validation/export-android-analytics-final.log`、`validation/analytics-android-build-final.log`。
- 两个APK均验证签名有效，包含JNI桥、Adjust、热力引擎与ARM64运行库；权限包含网络和AD_ID，不包含READ_PHONE_STATE。两套BuildConfig已核对对应ArrowTrek的AppKey与API环境。
- 测试包：`output/1.0.15/ArrowLogic-1.0.15-analytics-debug.apk`；生产环境配置验证包：`output/1.0.15/ArrowLogic-1.0.15-analytics-release-validation.apk`。后者仍为原生成工程的调试签名，不用于商店发布。
- 构建以`validation/analytics-source-manifest.json`记录的源快照为准。构建后其他工作仍在编辑`LocalPlayVerification.cs`和`WithdrawView.cs`，这些后续改动已保留在工作区，未覆盖，也未包含在本次APK快照中；SDK接入相关源码与构建一致。同期较早的支付等待页布局更新已包含在最终编译中。
- 未安装/运行APK，未做真实投放归因、SDK后台报表或首页接口入库验证；WebGL预览未重建。

后续已接入按钮点击与页面曝光，见 [UI事件上报](UI-EVENT-TRACKING.md)。首批UI事件会等待本次首页登记完成；非Android预览也可能由这个依赖触发首页登记，QA验证模式仍不发真实请求。
