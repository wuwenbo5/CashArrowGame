# Arrow Logic Replica

Unity 2022.3.62f2c1/C# 本地可玩开发版。使用原包UI基线与100关数据，核心逻辑独立实现。

运行：`bash tools/run_local.sh`

Unity WebGL：`bash tools/build_web.sh` 构建，`bash tools/run_web.sh` 启动，然后打开 http://127.0.0.1:8099/。构建产物为 `builds/WebGL`，见[Web 预览说明](docs/WEB-PREVIEW.md)。

源码奖励规则已更新：前8关通关奖励每关递减20，第5关累计通关奖励525，第8关起固定5；Web预览已更新，Android/Mac包尚未重打包。见[关卡奖励配置与验证](docs/STAGE-REWARDS.md)。

编辑器打开此目录；详情见 [交付说明](docs/DELIVERY.md)。原包服务不可用，非完整发布版。

Android测试包：output/1.0.1/ArrowLogic-1.0.1-test.apk（调试签名、arm64）。详情见docs/ANDROID-1.0.1.md。

最新测试包：[1.0.2消除奖励效果修复](docs/ANDROID-1.0.2.md)，APK位于output/1.0.2/ArrowLogic-1.0.2-test.apk。

最新测试包：[1.0.3重试按钮与连消音效修复](docs/ANDROID-1.0.3.md)，output/1.0.3/ArrowLogic-1.0.3-test.apk。

最新测试包：[1.0.4单琴键音](docs/ANDROID-1.0.4.md)，output/1.0.4/ArrowLogic-1.0.4-test.apk。

最新测试包：[1.0.5碰撞与消除音区分](docs/ANDROID-1.0.5.md)，output/1.0.5/ArrowLogic-1.0.5-test.apk。

最新测试包：[1.0.6错误线条震动](docs/ANDROID-1.0.6.md)，output/1.0.6/ArrowLogic-1.0.6-test.apk。

最新测试包：[1.0.7震动延长至150ms](docs/ANDROID-1.0.7.md)，output/1.0.7/ArrowLogic-1.0.7-test.apk。

最新测试包：[1.0.8全部去除广告逻辑](docs/ANDROID-1.0.8.md)，output/1.0.8/ArrowLogic-1.0.8-test.apk。

最新测试包：[1.0.9任务中心Tab红点按可领取状态刷新](docs/ANDROID-1.0.9.md)，output/1.0.9/ArrowLogic-1.0.9-test.apk。

最新测试包：[1.0.10任务奖励弹窗领取按钮补齐](docs/ANDROID-1.0.10.md)，output/1.0.10/ArrowLogic-1.0.10-test.apk。

最新测试包：[1.0.11主界面任务按钮红点按可领取状态刷新](docs/ANDROID-1.0.11.md)，output/1.0.11/ArrowLogic-1.0.11-test.apk。

最新测试包：[1.0.12任务中心Tab重复点击保持选中](docs/ANDROID-1.0.12.md)，output/1.0.12/ArrowLogic-1.0.12-test.apk。

最新测试包：[1.0.13任务列表进度条横向填充](docs/ANDROID-1.0.13.md)，output/1.0.13/ArrowLogic-1.0.13-test.apk。

最新测试包：[1.0.14设置页Switch开关图案重叠修复](docs/ANDROID-1.0.14.md)，output/1.0.14/ArrowLogic-1.0.14-test.apk。

最新测试包：[1.0.15修复关闭开关后按钮消失](docs/ANDROID-1.0.15.md)，output/1.0.15/ArrowLogic-1.0.15-test.apk。

棋盘底点与箭头消除留痕已接入 Unity/WebGL，参照原包格子差集与圆点资源，见[实现与验证](docs/BOARD-DOTS.md)。

主界面底部本地播报已恢复，含姓名掩码、金额富文本、头像随机切换及纵向滚动，见[实现与验证](docs/HOME-BROADCAST.md)。

通关成功弹窗已按原 `UIGameSettlement` 逻辑接入 OutBack 缩放、分组淡入、光效旋转、金额呼吸与 Claim 退场动画，并还原 3 个 UIParticle / 5 个 ParticleSystem 的彩带、礼花与彩虹雨粒子，见[实现与验证](docs/SETTLEMENT-ANIMATION.md)。

首次启动协议提示已按原包加入，包含 Privacy Policy 链接、Continue 按钮与本地同意状态保存，见[配置与验证](docs/PRIVACY-PROMPT.md)。Web预览已更新。

第一关已加入原包手势动画与 `Tap to clear arrows` 提示，首次按下箭头后隐藏手势，见[第一关引导](docs/FIRST-LEVEL-TUTORIAL.md)。

客服与提现接口共用 API 环境配置：Android 按 Gradle debug/release 从 BuildConfig 读取测试/生产地址，非 Android 使用测试地址，见[API 环境配置](docs/API-ENVIRONMENT.md)。

国家接口 `ip/getCity` 已接入首启流程，成功后永久缓存国家、接口语言与展示倍率；失败按设备信息兜底。WebGL 沿用参考工程跳过网络请求，见[国家配置](docs/COUNTRY-CONFIG.md)。

`user/config/get` 在国家配置成功结果就绪后立即发起，控制首页提现开关及普通/强制更新提示；每次启动重新获取，失败在前台退避重试，见[启动配置](docs/USER-CONFIG.md)。

Android 已接入热力引擎与远程 Token 初始化的 Adjust，归因清洗后通过统一首页登记上传 `track/game-event`；配置、导出保留方式与验证范围见 [Android SDK 接入](docs/ANDROID-ANALYTICS.md)。

`track/button-click` 与 `track/page-exposure` 已接入统一UI事件服务，参数、英文编码、页面来源和排除规则见 [UI事件上报](docs/UI-EVENT-TRACKING.md)。

原始金币首次超过500时新增提现引导，展示余额与里程碑提示，主按钮直达提现页；规则和文案配置见 [提现引导](docs/WITHDRAWAL-GUIDE.md)。

Android debug包的所有项目业务HTTP请求输出配对的请求/响应日志，release关闭；查看方式与范围见 [Debug网络日志](docs/DEBUG-HTTP-LOG.md)。

项目业务接口的`X-Api-Key`已集中到统一配置并按ArrowTrek逐接口对齐，见 [API Key配置](docs/API-KEYS.md)。

网络错误提示已按“接口+业务错误码”统一管理：仅下单4011可展示后端message，其余使用通用提示，详见 [网络错误提示](docs/API-ERROR-MESSAGES.md)。

支付明确失败后新增鼓励式挽留弹窗，主按钮返回支付方式选择，受whetherRetain控制；说明与文案位置见 [支付失败挽留](docs/PAYMENT-RETENTION.md)。
