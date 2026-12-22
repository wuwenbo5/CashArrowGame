# 网络错误提示

参考 ArrowTrek 当前 `CashWait.ts` / `HWL_Pay.ts`：只有下单接口 `game-order/submit` 的业务错误码 `4011` 可以展示服务端 `message`。不按 HTTP 状态码401或字符串前缀判断。

统一规则位于 `Assets/Scripts/Core/ApiRequestError.cs`：

| 条件 | 用户看到的提示 |
| --- | --- |
| game-order/submit、HTTP200、无传输错误、JSON中整数code=4011，message为有效非空字符串 | 该条message，按纯文本显示 |
| 其他业务错误码或其他接口，即使code=4011 | 通用提示 |
| HTTP非200、断网、超时、取消、响应不是合法JSON、缺失字段、空message | 通用提示 |

通用文案：`Please check your network and try again.`，与参考工程的下单失败兜底一致。允许的message还需不超过500字符且不含异常控制字符，避免错误响应撑坏界面。字符串形式的code、数字/对象形式的message不当成有效业务错误文案。

`WithdrawApi`保留结构化的HTTP状态、业务码和安全用户提示，通过`Action<ApiRequestError>`传递给页面。不再使用`submit:4011 ...`字符串前缀，不再把HTTP错误正文拼到用户提示。原始请求/响应仍由既有debug网络日志记录并按原规则脱敏。

商品查询失败、下单失败、客服登记/反馈失败都使用`NetworkErrorToast`：在当前页面显示3.5秒提示条，不关闭当前页面，不清空输入，不自动重试订单。重复失败替换旧提示，服务端文案关闭Unity Rich Text解析。支付下单失败会解除submitting状态以允许用户重试。

商品查询和客服接口没有允许直出后端文案的错误码；4011仅属于下单接口白名单。后续新增可展示业务码时，应在统一策略中按“接口+错误码”添加，不允许页面直接显示任意服务端message。

国家、启动配置、埋点等自动请求保留现有静默重试/失败行为，不因网络不稳定连续弹提示。支付取消/三方支付失败的本地提示与表单校验提示保持原有规则。

验证覆盖HTTP200业务4011、未允许错误码、其他接口同码、HTTP4xx/5xx、超时、空message、错误JSON、类型错误、异常控制符与过长文案；还验证提示条不会关闭支付页面、重复替换、纯文本显示及失败后可重试。没有向后端提交订单或反馈。

结果见`validation/api-error-results.json`。

本次结果：5215条核心/资源断言通过，新增40条错误策略及UI断言；Android导出与debug/release组装通过，两个APK均验证签名及新错误策略打包。debug测试包位于`output/1.0.15/ArrowLogic-1.0.15-api-error-debug.apk`。本次未安装真机或重建WebGL，未提交真实订单或反馈。
