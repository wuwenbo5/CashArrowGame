# Android测试包1.0.14（15）：设置页 Switch 开关图案重叠修复（已被1.0.15替代）

> 注意：本版关闭开关会因 `Checkmark` 为 `Background` 子节点而被一并隐藏，导致开关按钮消失，请使用 1.0.15。


本轮修复用户反馈：设置页面 Switch 按钮下面还能看到一个图案。

## 原因与修改

- 原因：设置页每个开关的 `Background`（`btn_on` 整图）和 `Checkmark`（`btn_off` 整图）都是完整 Switch 图案。原 `Toggle()` 绑定方式把 `Checkmark` 交给 Unity `Toggle.graphic` 淡入淡出，而 `Background` 始终显示，开关为开时两张图案同时可见并错位重叠，看起来像底下多出一个图案。
- 修改 `Assets/Scripts/GameApp.cs`：新增 `SwitchToggle()` 并用于 Settings 面板三个开关（Music/Sound/Vibrate）。改为互斥显示：开时仅显示 `Background`（`btn_on`），关时仅显示 `Checkmark`（`btn_off`）；`toggle.graphic=null`，状态切换和回调行为不变。任务中心 Tab 仍沿用原 `Toggle()`（选中遮罩叠在 Tab 底图上，显示正常）。

## 构建与验证

- Unity 2022.3.62f2c1 编译通过；`RecoveryBuild.Verify` 4843 条核心/资源断言通过。
- Android 构建成功（0 errors / 15 warnings）；`tools/verify_apk.py` 12/12 项包结构、签名、权限、版本与100关数据一致性检查通过。
- 未安装手机、未做实机验收。

包名 `local.arrowlogic.replica`，version 1.0.14 / versionCode 15，调试证书不变，可覆盖安装。APK 26278810 字节，SHA256 `e03e24778c23c4869a4d9e3d3d68e1d4ddbcd11c2faf73b1a33c0baebf234dfa`。详见 `validation/android-1.0.14/verification.json`。
