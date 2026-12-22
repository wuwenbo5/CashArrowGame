# Android测试包1.0.9（10）：任务中心 Tab 红点修复

本轮修复用户反馈：任务中心弹窗中 Daily Tasks / Career Tasks 两个 Tab 上的红点一直不消失。

## 原因与修改

- 原因：UI 基线中的 `m_imgDailyHong`、`m_imgCareerHong` 始终处于激活状态，`QuestPanel()` 构建任务列表时从未根据任务状态刷新这两个节点。
- 修改 `Assets/Scripts/GameApp.cs` 的 `QuestPanel()`：打开面板以及切换 Tab、领取奖励后重绘时，按 `quests.Any(q => q.IsDaily/!q.IsDaily && Economy.CanClaim(q, Save))` 分别设置两个红点的显隐。
- 效果：仅当对应 Tab 下存在可领取任务时显示红点；领取后面板立即重绘，红点随之消失；没有可领取任务时不显示。

## 构建与验证

- Unity 2022.3.62f2c1 编译通过；`RecoveryBuild.Verify` 4843 条核心/资源断言通过。
- Android 构建成功（0 errors / 15 warnings）；`tools/verify_apk.py` 12/12 项包结构、签名、权限、版本与100关数据一致性检查通过。

包名 `local.arrowlogic.replica`，version 1.0.9 / versionCode 10，调试证书不变，可覆盖安装。IL2CPP ARM64，minSDK 24，targetSDK 36。未安装手机、未做实机验收。详见 `validation/android-1.0.9/verification.json`。
