# Aurora Jewel · 全界面 UI 重设计（效果图）

用 **qwen-image-3.0-pro**（百炼 `bl image edit`）对现有界面截图做重设计的概念图。
**仅设计稿，未改工程代码。**

## 方向：Aurora Jewel

深靛紫星空 + 极光冷光，磨砂玻璃卡片 + 淡紫细描边；蜜金渐变主按钮，薄荷青强调色；
大圆角、软阴影、微 3D 光泽，标题用圆润粗体展示字，正文用清晰无衬线字体。

| 色板 | 参考色 |
| --- | --- |
| 午夜底 | `#0E0A26` → `#1C1245` |
| 皇家紫面板 | `#3C2A8C` |
| 极光薰衣草描边 | `#C8B8FF` |
| 蜜金主操作 | `#FFB547` → `#FF7B3D` |
| 薄荷青强调 | `#4FE3C1` |
| 主文字 | `#F7F3FF` |

## 文件

- `00-contact-sheet.png` — 12 屏总览（1680×2376）
- `01-main-gameplay.png` — 主游戏界面
- `02-level-success.png` — 关卡成功弹窗
- `03-withdraw-main.png` — Withdrawal 主页面
- `04-withdraw-dropdown.png` — Withdrawal 支付方式下拉
- `05-withdraw-fee.png` — Platform Fee
- `06-withdraw-wait.png` — Waiting for Payment
- `07-withdraw-success.png` — Request Submitted 成功弹窗
- `08-support.png` — Support
- `09-settings.png` — Settings
- `10-tasks.png` — Task Center
- `11-withdraw-guide.png` — Withdraw Guide（MILESTONE REACHED）
- `12-payment-retention.png` — Payment Retention
- `refs/` — 从 `validation/` 截图裁出的参考图
- `prompts.py` — 本轮 `qwen-image-3.0-pro` 的公共美术方向和逐屏提示词
- `alternates/` — 02 / 05 / 10 因初版文字错乱，保留了首次生成版本；最终版为更严格的文字提示词重试结果
- `preview.html` — 浏览器画廊

## 说明

- 模型：`qwen-image-3.0-pro`；输出 1080×1920；`watermark=false`，`prompt-extend=false`。
- 参考截图来自当前工程 `validation/` 下最新一轮（含底部 Pay Now / 渠道图标 / 新返回键 / 更新后文案）。
- 画面内个别文案/数字可能出现 AI 生成误差，属概念稿层面；若要落地需要逐屏确认并改代码。
- 首轮共 12 屏；02 / 05 / 10 各重试一次修复文字错乱。
