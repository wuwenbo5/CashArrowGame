# API Base URL 环境

Unity 实现沿用 ArrowTrek `HWL_Const.ts → apiBaseUrl()` 的规则：非 Android 平台使用测试地址；Android 环境由 Gradle 的 debug/release build type 决定，C# 不依据 `Debug.isDebugBuild` 或运行时开关自行选择服务器。

| 运行环境 | Base URL |
| --- | --- |
| Unity Editor、WebGL、Mac、iOS 等非 Android 平台 | `https://tete.arrowsweep.win/api/` |
| Android debug | `https://tete.arrowsweep.win/api/` |
| Android release | `https://apap.arrowsweep.win/api/` |

## 配置与读取

Android 地址配置位于 `Assets/Editor/Android/ApiEnvironment.gradle`。`AndroidApiEnvironment` 在 Unity 生成 Gradle 工程后，将环境脚本、Java 桥和 R8 保留规则复制到 unityLibrary，并追加一次 `apply from`。无需修改 Unity 自带 Gradle 模板。

读取链路：

```text
Gradle debug/release → com.unity3d.player.BuildConfig.API_BASE_URL
→ local.arrowlogic.replica.ApiBridge.getApiBaseUrl()
→ ApiEnvironment.BaseUrl → ApiEnvironment.Url(接口相对路径)
```

Java 桥源文件位于 `Assets/Editor/Android/ApiBridge.java.txt`，生成时复制为 `.java`，避免 Unity 将编辑器构建模板误当作直接导入的原生插件。非 Android 测试地址位于 `Assets/Scripts/Core/ApiEnvironment.cs → TestBaseUrl`。

原生读取结果统一保留一个结尾 `/`。Android 桥或配置缺失、返回非 HTTP(S) 地址时，记录配置错误并返回空串，不回退测试服。HTTP 入口会在发送之前拒绝空地址，避免相对路径请求。

客服反馈的 `track/game-event`、`user/suggestion/submit`，以及提现的 `track/game-event`、`game-order/goods`、`game-order/submit` 均使用共享配置。`WithdrawApi.API_BASE` 保留为读取共享配置的兼容属性。

## 构建注意

Unity 当前 `RecoveryBuild.BuildAndroid` 使用 `BuildOptions.Development`，其 debug 变体对应测试地址。release 变体对应生产地址；签名方式不参与地址选择。已有 APK 不会因为修改源码或 Gradle 配置自动改变地址，需要重新构建。本次仅验证代码与 Gradle/Java 编译，不提交真实客服反馈或订单。

## 验证结果

Unity `RecoveryBuild.Verify` 共4985条核心/资源检查通过。其中环境检查覆盖非 Android 不调用原生桥、Android 读取 debug/release 地址、尾部斜杠规范化、缺失/异常配置不回退，以及客服与提现 HTTP 入口在空地址时直接结束。

构建钩子生成的独立 unityLibrary 验证工程通过 Gradle 7.5.1 / AGP 7.4.2 的 `compileDebugJavaWithJavac` 和 `compileReleaseJavaWithJavac`。随后分别运行两个变体编译出的 `ApiBridge.getApiBaseUrl()`，返回值与上表测试/生产地址一致。未打包 APK，未验证 Android 真机 JNI 调用。结果见 `validation/api-environment-results.json`，Unity 日志为 `validation/verify-api-environment.log`。
