# Android测试包1.0.11（12）：主界面任务按钮红点修复

本轮修复用户反馈：游戏界面左上角任务按钮上的红点一直存在。

## 原因与修改

- 原因：主面板 `uiarrowescapegamepanel` 的 `m_btnQuest` 下红点子节点 `m_imgHong` 在 UI 数据中始终激活，`Refresh()` 从未刷新它。
- 修改 `Assets/Scripts/GameApp.cs` 的 `Refresh()`：按 `quests.Any(q => Economy.CanClaim(q, Save))` 设置 `m_imgHong` 显隐。开局加载关卡、操作后重绘、领取奖励、跨天刷新、从后台恢复时都会更新；没有可领取任务时红点隐藏。

## 构建与验证

- Unity 2022.3.62f2c1 编译通过；`RecoveryBuild.Verify` 4843 条核心/资源断言通过。
- Android 构建成功（0 errors / 15 warnings）；`tools/verify_apk.py` 12/12 项包结构、签名、权限、版本与100关数据一致性检查通过。
- 未安装手机、未做实机验收。

包名 `local.arrowlogic.replica`，version 1.0.11 / versionCode 12，调试证书不变，可覆盖安装。APK 26277718 字节，SHA256 `93dbb8fc3f94929c97f5e11a3a0241e9d0d0c8b5bccc231868953dfccdf17f81`。详见 `validation/android-1.0.11/verification.json`。
