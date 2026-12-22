# Android测试包 1.0.3（4）

针对用户1.0.2实机反馈：三条命用完Try Again无反应；连消音调变化不对。

Try Again原节点只有Button，文字是唯一可射线命中的Graphic；OriginalUi导入统一关闭Text.raycastTarget后，该按钮没有命中面。GameApp.Bind现在为没有Graphic的按钮补透明Image并启用射线命中，整个按钮矩形都能点击；布局与原文字保留。测试必须经过GraphicRaycaster的首命中→PointerDown/Up/Click，不能只调用onClick或Submit掩盖问题。

音效此前全部共用一个AudioSource，修改pitch会影响同源仍在播放的OneShot；现在使用GameAudio池为重叠音效分配独立AudioSource，直到声音结束才复用，避免点击音或UI音把奖励音拉回原调。音效关闭/重开停止，前后台暂停与恢复。

原证据：UpdateRewardCombo(23886)使用powf(1.0594631433486938,min(12,2*floor(previous/5)+.2*(previous%5)))，2秒含边界；常量来自原libil2cpp.so虚址0xbae5c8和0xbae68c。之前2^(半音/12)的数学公式本身近似等价，错误主要在声音共享、触发时机和碰撞漏重置。ContinuousMoveCoroutine(23947)在CanPieceEscapeSafely之后立即调用UpdateRewardCombo，碰撞分支调用ResetRewardCombo；本轮对齐这两个调用位置。1–7点击音保留独立5秒窗口/循环，pitch1，不把它与奖励音阶混为一套。

包名local.arrowlogic.replica、Android Debug签名不变，版本1.0.3/code4，IL2CPP arm64，minSDK24/targetSDK36。可覆盖同签名测试包并保留存档。广告/支付仍不可用；原UI仅作本地开发基线；原粒子/教程/精确时序等既有差异保留。本轮不远程操作手机，Android触摸与实听需用户复测。

验证：4843条编辑器核心/资源断言通过；本地Metal Player两分辨率GraphicRaycaster首命中与完整pointer链通过，六次消除音高/原触发点/碰撞重置及声部音高隔离通过。证据validation/regression-1.0.3/PASS.txt、failure-540.png、failure-360.png、validation/player-fix-1.0.3.log。上述自动化检查没有对Android设备实听或物理触摸作已通过结论。

最终APK `output/1.0.3/ArrowLogic-1.0.3-test.apk`，26273418字节，SHA256 `a8c8c15b17edc0bdc6e21f8d576dcd943e9db7860fc086ec91e39c6e110aad82`。11/11包检查通过，构建0 errors、15 warnings；证书与1.0.2相同。完整结构/签名证据validation/android-1.0.3/verification.json。
