# X-Api-Key 与 ArrowTrek 对齐

参考：`/Users/wuwenbo/work/ArrowTrek/assets/Script/HWL_Tool/HWL_Tools.ts`及各接口实际调用。使用常量Base64解码后的值作为请求头，不能直接发送Base64字符串，也不重复解码已有明文。

本次核对发现原项目实际值已一致；改为统一配置与请求头选择入口，避免Country、Support、Withdraw等模块各自维护密钥副本。没有因为国家接口失败而将其改用track/pay Key。

| 接口 | ArrowTrek配置 |
| --- | --- |
| ip/getCity | X_API_KEY_COUNTRY |
| user/config/get | X_API_KEY_TRACK_PAY |
| track/game-event | X_API_KEY_TRACK_PAY |
| track/button-click、track/page-exposure | X_API_KEY_TRACK_PAY |
| game-order/goods、game-order/submit | X_API_KEY_TRACK_PAY |
| user/suggestion/submit | X_API_KEY_TRACK_PAY |

`ApiCredentials.Apply(request)`按URL路径统一设置`X-Api-Key`，支持带查询参数的GET及测试/正式BaseUrl。未知接口显式报配置缺失，避免误用国家Key或其他组。预留`track/coin-change`的共用Key映射，不新增该接口调用。

配置位于`Assets/Resources/Recovery/Data/CountryApi.json`、`Assets/Resources/Recovery/Data/TrackPayApi.json`；统一读取入口为`Assets/Scripts/View/ApiCredentials.cs`。Base64仅为配置编码，不属于保密措施。国家Key与track/pay Key是两组不同值；两组均直接从参考工程当前常量复制。

`WithdrawApi.API_KEY`保留为统一配置的兼容getter；Support不再保存独立常量。Country、UserConfig、HomeExposure、UiEvent、Withdraw、Support全部通过Apply写入请求头。第三方SDK及第三方收银台请求不加业务服务端Key。

日志继续脱敏，不展示明文Key。比对结果只记录是否一致，不将Key值写入验证日志。

验证：`ApiCredentialsVerification`对两种环境、各端点、查询参数和所有发送模块进行检查；`validation/api-key-reference-comparison.json`记录与参考常量逐字节比对的布尔结果，最终构建结果见`validation/api-key-results.json`。未向真实接口发送测试请求。

本次验证：5175条核心/资源断言通过，新增27条Key分配检查；两组Key与参考工程编码和解码后的字节均相同。Android导出和debug/release组装通过，已确认APK包含统一配置类并通过签名验证。记录见`validation/api-key-results.json`；测试包`output/1.0.15/ArrowLogic-1.0.15-api-key-debug.apk`。本次未重新安装真机或重建WebGL，未向后端发送测试请求。
