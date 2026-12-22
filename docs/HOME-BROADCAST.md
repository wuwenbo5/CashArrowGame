# 主界面底部文字播报

修复 `GameApp.Awake` 主动清空 `m_textBroadcastText`、隐藏四个头像导致广播只剩背景的问题。主页现由 `MainBroadcast` 播放原包的纵向翻条动画；使用同一份 Unity C# 构建 WebGL。

## 原包规则

以下均来自 `UIArrowEscapeGamePanel`，没有套用提现页 `UIWithdraw` 的横向跑马灯。

- 姓名从包内 `RandomNames` 的 430 条记录随机选择，保留重复记录的权重。当前工程已有 `Recovery/Data/tables.json → RandomNames.rows`，直接复用。
- 空白姓名使用 `Player`，最多尝试随机取名 8 次。掩码规则：长度 1–2 的姓名末尾加 `***`；长度 3–5 保留首尾字符；长度大于 5 保留前三字符与最后字符。空白最终显示 `Pla***r`。
- 金额池为 500、1000、2500；货币与文案从包内本地化表读取。
- 英文文案：`Congratulations {0} on successfully withdrawing <color=#ff0000>{1}!</color>`；货币格式 `${0:F2}`。
- 每条随机显示四个原头像之一，换条时再次随机，允许连续两次相同。
- 停留 10 秒，再用 0.35 秒向上滚出（InQuad）；换消息和头像、把文字移至下方；再用 0.35 秒滚入原位（OutQuad）。周期 10.7 秒，无横向移动。
- 移动距离为 `max(textRect.height + 10, 30)`；使用独立时间更新，不受游戏 `timeScale` 影响。
- 字号初始 30，若超出文本框宽度则按比例缩小并限制在 20–30，单行富文本显示。

这是原包本地随机生成的 UI 内容，不是服务器交易通知，不代表实际支付或其他玩家的交易记录；本工程支付入口仍为不可用的本地预览。

## 静态证据

原始证据位于 `../base-analysis-20261130/evidence`：

| 内容 | 反汇编与资源 |
| --- | --- |
| 初始化本地姓名表、四头像、首次播报 | `24150-UIArrowEscapeGamePanel-InitBroadcast.txt` |
| 文案、本地化和随机金额 | `24153-UIArrowEscapeGamePanel-BuildBroadcastMessage.txt`，`0x1c5c8fc` |
| 取名及掩码 | `24154-UIArrowEscapeGamePanel-GetRandomBroadcastName.txt`；`24155-UIArrowEscapeGamePanel-MaskBroadcastName.txt`，`0x1c5cafc` |
| 金额数组 | `24158-UIArrowEscapeGamePanel-.ctor.txt`；原 metadata 明文 offset `0x43e518` 三个 int 为 500、1000、2500 |
| 10秒停留、上下滚动、独立时间和循环 | `24152-UIArrowEscapeGamePanel-StartBroadcast.txt`；`24169-<>c__DisplayClass110_0-<StartBroadcast>b__0.txt` |
| 头像随机选择 | `24157-UIArrowEscapeGamePanel-ShowRandomBroadcastAvatar.txt` |
| 字号适配 | `20380-UITextFitExts-FitSingleLine.txt` |
| 销毁停止 | `24113-UIArrowEscapeGamePanel-OnDestroy.txt` → `24156-UIArrowEscapeGamePanel-StopBroadcast.txt` |
| 本地文案及姓名 | `tables.json → RandomNames/Language`；`analysis/language.json → commonText_Withdraw/common_CurrencyFormat` |

导出的原 UI 中背景和文字是兄弟节点，原 `EnsureBroadcastMask` 却把 `RectMask2D` 放在背景上，无法直接裁剪兄弟文字。本次保持文字原坐标、尺寸和头像结构，将文字挂在背景下，从而使原意中的裁剪生效。背景及头像取消射线拦截，不影响棋盘或底部按钮。

## 验证

新增回归覆盖原名字表数量和重复项、所有掩码长度分支、无效名字回退、金额池、精确英文文案与金额颜色、10秒停留、上下滚动曲线、换条时机、连续循环，以及初次文字非空、仅一个头像激活、正确遮罩和字号。

构建日志和完整断言清单：`validation/build-webgl.log`、`validation/core-tests.txt`。

本轮结果：Unity WebGL 构建成功（0 errors / 1 warning），4933 条核心/资源断言通过。内置浏览器已确认条内文字、红色金额和头像可见，并观察到下一条姓名及头像自动切换；浏览器错误日志为空。
