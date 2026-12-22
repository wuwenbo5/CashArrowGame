# Android测试包 1.0.2（3）：消除奖励效果

用户在1.0.1真机安装后反馈消除线条没有特效。检查确认该版只有蛇形离场与连击着色，没有接入MoneyFlyEffect；不是手机开关或性能故障的已证实结论。

1.0.2接入原UI钞票Sprite散开→飞向余额、奖励冒字、余额图标脉冲。特效层挂在Canvas直接子级，位于盘面RectMask2D之外；Graphic均不接收输入。逐箭头触发，碰撞不发奖励，末根离场后等待奖励效果结束再结算；重开清除，后台暂停，返回后继续。收益仍由原逻辑提交，特效没有增加或重复记账。

依据原包`moneyflyeffect`资源，容器f4d67acbcbd950c4184f464b4cf10f30、path_id=3，raw SHA256 2c74189c5efa4eb8177136cc752f13624433afc01befc13d4a9af33efd09dc11。payload中Dependency列表之后，offset152起解码：count7、size80×80、scatterRadius180×120、scatterDuration.35、flyDuration.55、targetPulseDuration.18、textDuration2、fontSize50、color(1,.6786901,.2,1)、offset(50,-20)、moveUp100。方法24503–24512为Play/CreateCoin/PlayTargetPulse/PlayRewardText等。

当前使用原预制体默认Sprite `31ea4fcce798a2f4b896a050b767cfa7_2`，并重建UGUI动画。未恢复原DOTween全部曲线、原预制体文本组件或全部20个ParticleSystem，不能称原特效完整等价。源配置数值已核对；本地运行证据见validation/effects-1.0.2。

## 图标来源

图标由本工程tools/create_launcher.sh调用本地ImageMagick7.1.2-36生成：512×512紫色渐变底（#ae94ff→#6846c0），白色折箭头。文件Assets/Resources/Recovery/Launcher.png，由RecoveryBuild.Prepare设置Unity PlayerSettings，Android构建导出各密度app_icon.png。它是本工程测试图标，不是原APK提取的应用图标，不是Unity默认图标，也没有调用在线生图。1.0.2保留此图标。

## 验证与交付

包名local.arrowlogic.replica，沿用Android Debug证书，versionCode3，可覆盖同签名1.0.1并保留存档。IL2CPP arm64、minSDK24/targetSDK36。沿用本地开发基线与服务不可用约定，不生成AAB或发布。

用户报告1.0.1已经真机安装试玩。1.0.2的Android设备运行由后续真机验收确认；本轮没有远程操作手机。本地Unity Player已通过3次消除各7钞票动态位置检查、目标到达误差≤0.1、碰撞无奖励效果、重开无残留及结算等待检查；截图scatter-0/1/2已目视核对。原版动态时序尚未逐帧对照。4804条核心/资源断言通过，APK结构/签名11/11项通过。

最终APK：`output/1.0.2/ArrowLogic-1.0.2-test.apk`，26265622字节（约25.05 MiB），SHA256 `29ba8cdfe6d8b74910bb71aafbc49618ab79734821c21e5bddcfd2019c83079f`。构建0 errors、15 warnings；证书SHA256 `f2850264678860a8f2419be89dfa6cb8026067214a21d0a3321df41a0a59b637`，与1.0.1一致。验证记录`validation/android-1.0.2/verification.json`、`validation/effects-1.0.2/PASS.txt`、`validation/player-fx-1.0.2.log`。
