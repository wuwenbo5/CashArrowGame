# Debug 请求与响应日志

项目业务接口统一经过 `NetworkDebugLog.Exchange`。Android日志开关从JNI `ApiBridge.isDebugPackage()`读取当前Gradle `BuildConfig.DEBUG`，不依赖Unity是否以Development导出。因此同一份Unity导出工程：debug开启，release关闭；原生桥缺失时不输出正文日志。Editor及其他平台只在Debug/Development启用。

每次实际发送请求生成两个 `Debug.Log` 事件，共用递增id：

```text
[HTTP][Request] {"id":"1","method":"POST","url":"...","body":"...","timeoutSeconds":5}
[HTTP][Response] {"id":"1","response":"服务端返回内容"}
```

请求在SendWebRequest前记录，响应在业务回调/解析前记录。JSON正文作为字符串保存于外层JSON中，换行由JSON转义；GET参数在URL中。没有请求体或响应体时为空字符串。响应日志仅保留请求id和服务端response正文，不打印请求头、响应头、URL、状态码或耗时；断网、超时、取消额外记录error；启动异常也补响应行。完成回调、显式结束和作用域清理共享去重状态，避免重复响应日志。每次重试使用新id和独立日志对。未发送的缓存命中、参数校验失败、排队后丢弃等不伪造网络日志。

API Key、Authorization、Cookie、密码、Token等按字段名递归脱敏；URL查询凭证也脱敏。正常业务字段、设备/归因字段及响应内容在debug包中可查看。release不输出本功能的请求/响应日志；原有业务告警和三方SDK日志不属于这一开关。

## 覆盖范围

- ip/getCity
- user/config/get
- track/game-event
- track/button-click
- track/page-exposure
- game-order/goods
- game-order/submit
- user/suggestion/submit

当前源码仅有一个直接SendWebRequest位置，后续项目接口也应使用统一Exchange。UserConfig首次同步发起的调用顺序保留。

此日志覆盖项目自行发送的HTTP业务请求。Adjust、热力引擎SDK内部流量由SDK自身日志控制；WebView/外部浏览器中第三方收银台网页与资源请求由网页容器控制，不会被伪装成项目业务请求的一对日志。本次没有拦截或修改SDK/收银台的网络实现。

## 查看与验证

Android Studio Logcat搜索 `[HTTP]`，或：

```sh
adb logcat -s Unity | rg '\[HTTP\]'
```

Unity Console也可搜索 `[HTTP]`；长响应正文在Logcat显示时可能受系统单条长度限制，程序仍只调用一次请求Log和一次响应Log，不人为拆成更多日志。

`NetworkLogVerification`检查凭证脱敏、Gradle debug开关保留、唯一发送出口等。`VerifyLoopback`仅请求本机127.0.0.1:18097，验证GET、POST、HTTP503、超时、取消和禁用输出，无真实设备数据、业务事件或支付。测试服务为`validation/debug-http-fixture.py`，测试记录为`validation/debug-http-loopback.txt`，最终结果见`validation/debug-http-results.json`。

## 本次结果

- 核心/资源断言5148条通过，本次新增7条；本机回环6种场景通过，5次开启日志的请求合计10条记录，禁用场景0条记录。
- Android导出成功，0 errors / 16 warnings；生成工程debug和release组装成功，原有归因JVM测试6项通过。
- 已检查实际编译的ApiBridge/BuildConfig字节码：debug读取值为true的BuildConfig.DEBUG，release直接返回false；JNI方法保留规则已同步。
- 两个APK签名验证通过，确认包含NetworkDebugLog、原生isDebugPackage和ARM64运行库。测试包：`output/1.0.15/ArrowLogic-1.0.15-network-log-debug.apk`。release配置验证包沿用原工程调试签名，仅用于验证。
- 构建与结果：`validation/export-android-debug-http-final.log`、`validation/debug-http-android-build.log`、`validation/debug-http-core-tests.txt`、`validation/debug-http-results.json`。本机临时HTTP测试服务已关闭。
- 未安装或运行Android APK，未验证真机Logcat显示；WebGL预览未重建。日志逻辑已通过本机真实UnityWebRequest的成功、HTTP错误、超时、取消与禁用测试。未向真实业务后端发送测试请求。

最新调整：请求日志也不再打印headers；响应日志只显示id与response正文，失败时补充error。此调整尚未重新打包安装到真机。

精简格式已通过6种本机回环场景验证，日志记录`validation/debug-http-compact-loopback.txt`，无headers输出，成功响应仅id/response，失败额外error。
