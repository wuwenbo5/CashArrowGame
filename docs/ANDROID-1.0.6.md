# Android测试包1.0.6（7）：错误线条震动

按用户要求，碰撞错误线条时增加60毫秒短震动（本次实现选择，非原包时长测量）。正常消除不震动；重复点击同一错误线条即使不再扣命，仍给震动反馈。沿用存档vibration设置，设置关闭时不发震动，音效关闭不影响震动开关。

CollisionHaptics调用Android Vibrator：API26及以上使用VibrationEffect.createOneShot，API24–25使用vibrate(long)，先检查hasVibrator；无硬件时跳过，调用异常记录warning，不中断玩法。构建后处理向Manifest添加android.permission.VIBRATE（普通权限，不需运行时弹窗）。其他平台验证触发请求，不模拟物理震动。

包名local.arrowlogic.replica，1.0.6/code7，调试证书不变，ARM64/minSDK24/targetSDK36，可覆盖测试包。正常单琴键、错误撞击音与Try Again等修复保留。本轮不远程操作手机，物理震感待用户真机确认。

本地Player已通过首次/重复错误线条震动请求、正常消除不触发、设置实际Toggle关闭后不触发、音效关闭而震动开启仍触发，并回归单琴键/撞击音/两分辨率Try Again。4843条编辑器断言通过。证据validation/regression-1.0.6/PASS.txt、validation/player-fix-1.0.6.log。仅验证请求链路，不把本地无震动硬件环境当成真机物理震感验收。

最终APK output/1.0.6/ArrowLogic-1.0.6-test.apk，26279314字节，SHA256 `6b0e7d86388b228494daf862c722dd63459e00c3fa44931a067945730217ac39`，12/12结构/签名检查通过（含VIBRATE权限）。调试证书与旧版一致。
