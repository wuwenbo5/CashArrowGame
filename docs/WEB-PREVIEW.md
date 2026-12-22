# Unity WebGL 本地预览

本预览直接构建 `ArrowCashReplica` Unity 2022.3.62f2c1 工程的 `Assets/Scenes/Main.unity`。使用本工程的 C#、UI 和奖励配置；输出目录是 `builds/WebGL`。

```sh
bash tools/build_web.sh
bash tools/run_web.sh
```

浏览器访问 http://127.0.0.1:8099/ 。WebGL 页面使用 `ArrowPortrait` 模板，画布保持 9:16 竖屏并适配窗口高度。构建关闭压缩，普通 Python HTTP 服务即可提供正确的脚本与 Wasm 文件。

新奖励规则见 [关卡奖励](STAGE-REWARDS.md)：第1–8关通关奖励分别为145、125、105、85、65、45、25、5，此后固定5。任务与每支箭头的奖励额外计入游戏余额。

浏览器存档使用 Unity 的 WebGL 文件系统，与 Mac 和 Android 存档独立。Unity WebGL 依赖浏览器的本地存储；首次交互后浏览器才会允许音频播放。

最新构建日志：`validation/build-webgl-user-config.log`；构建摘要：`validation/user-config-webgl-build-summary.json`。本次构建成功，0 errors / 1 warning，核心/资源断言5066条通过。已在内置浏览器确认启动配置成功下发、服务端版本1.0.4的普通更新提示及Later关闭、首页提现按钮和气泡显示、第一关引导及底部播报，控制台无警告或错误。

棋盘已加入参照原包的箭头底点与消除留痕，位置、颜色、缩放反馈和清理规则见 [点阵说明](BOARD-DOTS.md)。已在当前 Web 预览验证消除留点、缩放、拖动与重开清空。

主界面底部播报文字与头像已恢复，参照原包每10秒纵向翻条，详见[主页广播](HOME-BROADCAST.md)。

首次启动协议弹窗已加入，文案、链接与原启动画面见[协议提示说明](PRIVACY-PROMPT.md)。可访问 http://localhost:8099/ 查看当前首次访问提示；与127.0.0.1的浏览器存储相互独立。用户点击 Continue 后保存状态，后续启动跳过提示。

第一关已接入原包 `guide3` 两秒循环手势动画及 `Tap to clear arrows` 提示，参见[第一关引导](FIRST-LEVEL-TUTORIAL.md)。第一次按下任意箭头后隐藏手势、保留文字，后续关卡不再显示此引导。

国家配置已接入原生首启流程，见[国家配置说明](COUNTRY-CONFIG.md)。WebGL 与参考工程一样跳过 `ip/getCity` 网络请求，不写入伪成功缓存；真实接口实测403，服务端成功回包尚未验证。

启动配置已接入，见[启动配置说明](USER-CONFIG.md)。WebGL在预览国家初始化后请求`user/config/get`；本次浏览器取得有效配置。原生getCity独立探测仍返回403，因此原生真实串行链路尚未验证。

最新提现引导构建：`validation/build-webgl-withdraw-guide.log`，摘要`validation/withdraw-guide-webgl-build-summary.json`，5141条断言通过，0 errors / 1 warning。金币首次严格超过500且提现开关开启时，空闲主界面展示一次引导；文案、条件与截图见[提现引导](WITHDRAWAL-GUIDE.md)。已在浏览器553.80金币的现有存档中观察到真实触发。

支付失败挽留已包含在最新WebGL构建：`validation/build-webgl-payment-retention.log`，5227条断言通过、0 errors / 1 warning；原生支付结果场景由Unity Player注入回调验证，浏览器本身没有原生支付回调。见[支付失败挽留](PAYMENT-RETENTION.md)。
