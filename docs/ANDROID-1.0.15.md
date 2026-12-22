# Android测试包1.0.15（16）：修复关闭开关后按钮消失

本轮修复 1.0.14 引入的错误：用户反馈点击关闭（切换开关为关）后，开关按钮全部消失。

## 原因与修改

- 原因：1.0.14 的 `SwitchToggle()` 用 `SetActive(Background, v)` / `SetActive(Checkmark, !v)` 切换开关图案显隐，但 `Checkmark` 是 `Background` 的子节点，关闭 `Background` 时子节点被一并隐藏，开关整体消失。
- 修改 `Assets/Scripts/GameApp.cs` 的 `SwitchToggle()`：不再停用 GameObject，改为切换两个节点的 `Graphic.enabled`（`Background` 的 Image 开时启用、`Checkmark` 的 Image 关时启用）。父子节点保持激活，关闭后端仍可接收点击，开启/关闭两种图案仍只显示其中一张，互不重叠。

## 构建与验证

- Unity 2022.3.62f2c1 编译通过；`RecoveryBuild.Verify` 4843 条核心/资源断言通过。
- Android 构建成功（0 errors / 15 warnings）；`tools/verify_apk.py` 12/12 项包结构、签名、权限、版本与100关数据一致性检查通过。
- 未安装手机、未做实机验收。

包名 `local.arrowlogic.replica`，version 1.0.15 / versionCode 16，调试证书不变，可覆盖安装。APK 26278570 字节，SHA256 `73b5d034e36904c917ea39d4f27fecd730a5a2f9bf8e9bb928474c35b35c4816`。详见 `validation/android-1.0.15/verification.json`。
