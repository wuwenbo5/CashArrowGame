# Android测试包1.0.10（11）：任务奖励弹窗领取按钮补齐

本轮修复用户反馈：任务列表中已完成任务的奖励弹窗底部按钮为空白。

## 原因与修改

- 原因：`uiquestrewardpanel` 的 `m_btnClaim` 使用纯白圆角底图（`0000000000000000f000000000000000_3`），其子节点 `Text (Legacy)` 只有描边/下划线标记、没有 `Text` 组件和文字，导致按钮显示为空白。
- 修改 `Assets/Resources/Recovery/original-ui.json` 中该面板：`m_btnClaim` 改用与结算弹窗一致的按钮底图 `c6d598823081cf84abbd2e156c9dbbff_2`（608×138），子节点补齐 `Text` 组件，文案 `Claim`，原字体、70号白字黑描边、居中，与 `uigamesettlement` 的 Claim 按钮样式一致。

## 构建与验证

- Unity 2022.3.62f2c1 编译通过；`RecoveryBuild.Verify` 4843 条核心/资源断言通过（含全部面板节点构建校验）。
- Android 构建成功（0 errors / 15 warnings）；`tools/verify_apk.py` 12/12 项包结构、签名、权限、版本与100关数据一致性检查通过。
- 未安装手机、未做实机验收。

包名 `local.arrowlogic.replica`，version 1.0.10 / versionCode 11，调试证书不变，可覆盖安装。APK 26279006 字节，SHA256 `9b615d272950daea9c14557f4e563a0035d752c1fbad4cd8731114eefd3b5be3`。详见 `validation/android-1.0.10/verification.json`。
