# Android测试包1.0.7（8）：延长错误线条震动

用户真机反馈60ms震动过短。本轮将碰撞震动延长为150ms，保留设置开关、重复碰撞震动、正常消除不震动及音效开关独立等行为。Android API24–25与26+均沿用同一DurationMs常量。时长为本轮调优选择，实际震感随设备变化，需真机复测。

包名local.arrowlogic.replica，version1.0.7/code8，调试证书不变，可覆盖安装。IL2CPP ARM64/minSDK24/targetSDK36，VIBRATE普通权限。未远程操作手机，其他复刻差异沿用既有记录。

Android构建成功，0 errors；4843条编辑器核心/资源断言通过，12/12包结构/签名检查通过。此次仅调时长，未重复本地Player功能回归，不作真机震感已验收声明。APK 26279306字节，SHA256 `f9d48c331d03d25ff22726573e4285046f9d7cad661944dfce7722d6d2e3145f`。
