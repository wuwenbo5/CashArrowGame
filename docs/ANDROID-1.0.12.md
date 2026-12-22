# Android测试包1.0.12（13）：任务中心Tab重复点击保持选中

本轮修复用户反馈：任务弹窗中再次点击当前选中的 Tab，会显示为未选中状态。

## 原因与修改

- 原因：`OriginalUi` 不会为 `group_16_Tabs` 创建 `ToggleGroup`，两个 Tab 各自独立工作，点击已选中的 Toggle 时会被取消勾选，回调不会重绘，界面停在未选中态。
- 修改 `Assets/Scripts/GameApp.cs` 的 `QuestPanel()`：为 `group_16_Tabs` 添加（或获取）`ToggleGroup`，设置 `allowSwitchOff=false`，并把 `m_toggleDaily`、`m_toggleCareer` 的 `Toggle.group` 指向它。这样再次点击当前 Tab 时 Unity 不允许关闭选中，切换 Tab 仍照常通过回调重建列表。

## 构建与验证

- Unity 2022.3.62f2c1 编译通过；`RecoveryBuild.Verify` 4843 条核心/资源断言通过。
- Android 构建成功（0 errors / 15 warnings）；`tools/verify_apk.py` 12/12 项包结构、签名、权限、版本与100关数据一致性检查通过。
- 未安装手机、未做实机验收。

包名 `local.arrowlogic.replica`，version 1.0.12 / versionCode 13，调试证书不变，可覆盖安装。APK 26278878 字节，SHA256 `92c2fdf76c0c29badaf155fb8b49446d5cbf871a8c7ee6c572dc9893312c1a01`。详见 `validation/android-1.0.12/verification.json`。
