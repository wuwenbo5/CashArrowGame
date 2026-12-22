# ip/getCity 国家配置

参考 `/Users/wuwenbo/work/ArrowTrek/assets/Script/HWL_Tool/HWL_Lan.ts`、`HWL_DeviceLocale.ts` 和 `Common/CashUtil.ts` 实现，接口地址沿用当前 `ApiEnvironment` 的 debug/release 环境规则。

## 请求与启动

协议同意后，先显示原 Loading 页面并初始化国家配置，再创建玩法界面。首次无成功缓存时请求：

```text
GET {BaseUrl}ip/getCity?countryCode=IN&appLanguage=en
Content-Type: application/json
X-Api-Key: 国家接口专用的客户端配置值
```

- `countryCode` 优先使用首选系统 Locale 的地区码；没有地区码时按参考工程的语言映射兜底，例如 hi→IN、id/in→ID。英语不强制映射美国。
- `appLanguage` 使用系统语言码。缺失的参数不拼入 URL，顺序固定为 countryCode、appLanguage。
- Android 原生桥 `ApiBridge.getDeviceLocale()` 读取 `Locale.getDefault().toLanguageTag()`，C# 解析首选语言和地区。原生方法不可用时退到系统 CultureInfo / Unity language。
- 3秒超时；网络失败、非200 HTTP、业务失败、缺少有效 countryCode、非法 JSON 均回退设备地区→语言默认地区→US。
- 同一进程并发初始化共用一轮请求。失败不写成功缓存，下次启动可以重试。
- 沿用参考工程浏览器预览行为：WebGL 不发送国家接口请求，有成功缓存则应用缓存，否则使用设备信息兜底（通常 US）。自动化玩法验证使用独立 US 数据，不读写真实国家缓存。

国家接口使用独立的 X-Api-Key，配置位于 `Assets/Resources/Recovery/Data/CountryApi.json`，取自参考工程的 `X_API_KEY_COUNTRY`，与客服/订单接口的客户端 key 不同。日志不输出 key。

## 结果与永久缓存

接受 `{code:200,data:{countryCode,appLanguage,multiplierUsd}}` 包装或直接返回字段的对象；可选 code 存在时必须为200，success 存在时必须为布尔 true。国家码统一大写，不按本地市场名单过滤合法的两位国家码；appLanguage 统一小写；无效倍率记为缺失。

成功结果整包落入 PlayerPrefs，保存请求时的地区、查询串、接口国家、接口语言、原始倍率、安装时生效倍率和时间戳。不按时间过期，不因切换系统语言/地区失效。缓存 key 以 BaseUrl 分隔测试和生产环境，避免 Unity 同包名覆盖安装时串用环境缓存。缓存损坏或缺少有效时间戳时重新请求。

## 参数及金额消费

- 客服和提现的 `track/game-event` 使用缓存国家码、接口回传的 appLanguage；没有接口语言时使用当前设备语言。
- `game-order/goods` 使用缓存国家码和当前设备语言，沿用 ArrowTrek 的 GET 口径。
- `game-order/submit` 使用缓存国家码和接口语言优先的上报语言。
- `multiplierUsd > 1` 时用接口倍率；否则用安装时地区的本地 Grade 分档作为展示倍率，成功后锁定。分档及货币符号仅摘取参考工程的对应配置，位于 `CountryMarkets.json`。
- 余额、箭头奖励、通关/任务奖励、主页播报、提现档位和平台费页面的金币金额统一通过 `CountryMoney` 展示。保留当前工程两位小数风格，档位使用千分位及最多两位小数。
- 只对展示值应用倍率，存档 gold、奖励计算、提现门槛比较和请求数据保持原始值。支付页服务端 price 按其 currency 展示，不乘金币倍率。
- 该接口的 appLanguage 用于后端参数，不自动把全部游戏界面改为对应语言。现有多语言 UI 接入范围保持独立。

## 验证边界

`CountryConfigVerification` 使用内存缓存及模拟传输覆盖 Locale、请求参数、包装/平铺响应、无效数据、安装倍率、真实价格不乘倍率、并发去重、永久缓存、切语言、浏览器跳过、403/超时兜底与下次启动重试，不修改玩家实际缓存或协议同意状态。

对测试地址发送了固定 IN/hi 参数的真实 GET 验证，返回 HTTP403；复查时遇到 TLS 握手超时。当前未验证到服务端成功回包，记录见 `validation/country-api-live-result.json`。未提交客服反馈或订单，未操作支付流程。

最终 WebGL 构建成功，0 errors / 1 warning，5027条核心/资源检查通过；已发布到 `http://127.0.0.1:8099/`，浏览器确认进入第一关、手势及底部播报正常，控制台无错误。该浏览器检查验证的是预览跳过国家请求的启动路径，不代表真实接口联通。

Android 原生桥经 Gradle debug/release Java 编译通过；在两个变体的独立 JVM 中验证 API 地址以及 en-IN、hi-IN、zh-Hant-TW、es-419 首选 Locale 的读取。未打包 APK，未验证 Android 真机 JNI。构建记录见 `validation/country-webgl-build-summary.json`、`validation/build-webgl-country.log`、`validation/country-native-results.json` 和 `validation/country-ui-results.json`。

响应解析采用 Unity 官方 `com.unity.nuget.newtonsoft-json` 3.2.1，以区分可选的 code/success、包装与平铺对象，以及数字/字符串形式的 multiplierUsd；缓存仍用 Unity JsonUtility 序列化。
