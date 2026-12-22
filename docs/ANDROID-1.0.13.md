# Android测试包1.0.13（14）：任务列表进度条改为横向填充

本轮修复用户反馈：Task Center 弹窗任务列表里的进度条样式不对，应为横向进度。

## 原因与修改

- 原因：任务列表填充图 `m_imgProgressFill` 是 `Image.Type.Filled`，但 `OriginalUi.Build` 创建 `Image` 时未设置填充方式，Unity 默认使用 `Radial360` 扇形填充，`fillAmount` 呈现为扇形而非横向进度。
- 修改 `Assets/Scripts/View/OriginalUi.cs`：所有 `Filled` 类型图片创建后统一设置 `fillMethod = Horizontal`、`fillOrigin = 0`（从左向右）。任务进度条按 `progress/target` 横向推进；其他 `Filled` 图片（主界面进度条、加载条、提现进度条）原本 `fillAmount=1`，不受影响。

## 构建与验证

- Unity 2022.3.62f2c1 编译通过；`RecoveryBuild.Verify` 4843 条核心/资源断言通过。
- Android 构建成功（0 errors / 15 warnings）；`tools/verify_apk.py` 12/12 项包结构、签名、权限、版本与100关数据一致性检查通过。
- 未安装手机、未做实机验收。

包名 `local.arrowlogic.replica`，version 1.0.13 / versionCode 14，调试证书不变，可覆盖安装。APK 26279082 字节，SHA256 `1d43f212c2635caf57c0ee4fcb196c5b897ceabcc39c1e331cbd38e98696bc67`。详见 `validation/android-1.0.13/verification.json`。
