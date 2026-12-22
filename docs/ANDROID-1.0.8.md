# Android测试包1.0.8（9）：全部去除广告逻辑

本轮按用户要求移除项目内全部广告逻辑，不保留任何广告入口、广告奖励分支、广告计数或广告文案。

## 代码与数据变更

- **广告入口与 UI**：从原UI基线中删除 `m_btnWatchAD`、`m_btnNoAD`、`m_btnFalseNoAD` 及其子节点（结算、任务奖励、Congratulations面板共46个节点）；任务奖励面板保留的确认按钮更名为 `m_btnClaim`。结算面板只保留 `m_btnClaim`，不再绑定或隐藏任何广告按钮。
- **广告任务**：加载任务表时过滤 `QuestType==2` 的看广告任务（ID 7–10），任务中心只显示登录任务与通关任务；`QuestProgress` 不再读取广告计数。
- **广告计数与奖励字段**：`SaveData` 删除 `ads`、`dailyAds`（同时删除由广告补给的 `hints`、`assists` 计数），`BonusRow` 删除 `ADBounsRatio`、`ADQuestBouns`，`Normalize`/`RefreshDay` 同步移除相关逻辑；场景序列化字段同步清理。原表 `ArrowQuestConfig.json`、`ArrowLevelBouns.json` 作为来源数据保留，代码不再读取广告字段。
- **广告复活与广告补给**：删除失败界面的 `Free Revive` 按钮、其广告复活绑定及 `Board.Revive()`，失败提示改为 `Don't give up! Try again.`；提示与辅助不再受广告补给限制，改为可无限使用，并隐藏原提示/辅助数量角标。
- **提示文案**：删除 `Watch N ads`、`Watch Ad to Claim` 等文案；原“广告或支付服务不可用”提示改为仅说明支付服务不可用（提现仍为本地预览占位，未接入支付）。
- **验证脚本**：`LocalPlayVerification` 对任务奖励确认按钮的引用同步改为 `m_btnClaim`。

## 构建与验证

- Unity 2022.3.62f2c1 编译通过；`RecoveryBuild.Verify` 4843 条核心/资源断言通过。
- Android 构建成功（0 errors / 15 warnings）；12/12 项包结构、签名、权限、版本与100关数据一致性检查通过。
- APK 内 IL2CPP 元数据扫描未发现 `Watch Ad`、`advertising`、`ADBounsRatio`、`WatchAD` 等广告相关字符串。
- 未安装手机、未做 Android 运行时验收；本轮未做本地 Player 回归（Player 进程在本机未正常启动，沿用编辑器断言与包检查证据）。

包名 `local.arrowlogic.replica`，version 1.0.8 / versionCode 9，调试证书不变，可覆盖安装。IL2CPP ARM64，minSDK 24，targetSDK 36。APK 26277986 字节，SHA256 `28ff9c096a66baf3e12a1b2b4777522e31907967a9d377e4e24b13563577ef53`。详见 `validation/android-1.0.8/verification.json`。
