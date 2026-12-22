# Withdrawal 返回按钮 · 重新设计素材

本目录是提现页（Withdrawal）标题栏左侧返回按钮的重设计。**已接入 1.0.22**：`WithdrawView.BuildHeader()` 使用 `Assets/Resources/Recovery/Textures/withdraw_btn_back_default.png` / `_pressed.png`，按压缩放由 `PressScaleFeedback` 实现；旧设计参数保留如下：
把原先的粉色圆形 `btn_return` 替换为与右侧 Support 同高、同圆角的「紫晶圆角返回键」。

## 规格

| 项目 | 值 |
| --- | --- |
| 视觉尺寸 | 108 × 108（参考分辨率 1080 × 1920） |
| 圆角 | 36（与 Support 的圆角 36 一致） |
| 位置 | 标题栏 Header 高度 180，左边距 24，垂直居中（中心 x=78, y=90） |
| 底色 | 纵向渐变 `#8061F0` → `#4D36BA`（沿用当前 Support 的紫渐变） |
| 内描边 | `#D1C2FF`，1.5–2 px，向内淡入约 3 px |
| 图标 | 白色左向 chevron，线宽 6.5，圆头圆角，约 28 × 50 |
| 按压态 | 0.94 缩放 + 底色提亮约 12%，80–100 ms；松开 120 ms 回弹 |
| 触控区 | 保持至少 110 × 110（视觉小于热区） |
| 交互 | 保持原动作：播放 `ui_button` 并 `CloseModal()` |

## 文件

- `back-button-default@3x.png` / `back-button-default.png` —— 正常态，324×324（3x）/ 108×108。
- `back-button-pressed@3x.png` / `back-button-pressed.png` —— 按压态。
- `back-button-default.svg` / `back-button-pressed.svg` —— 矢量源。
- `back-arrow-icon.png` —— 96×96 透明底白色 chevron（不含底）。
- `withdraw-header-before.png` / `withdraw-header-after.png` —— 从 `validation/withdraw-v2/01-withdraw-page.png` 的标题栏制作的 before / after（1080×180）。
- `withdraw-page-after.png`（1080×2226）、`withdraw-page-after-540.png` —— 完整提现页效果（after 按钮叠到真实页面截图）。
- `withdraw-back-design-sheet.png` —— 设计总览（before / after、状态、规格、调色）。
- `preview.html` —— 浏览器交互预览（文件直开）。
- `generate.py` —— 生成本目录 PNG/SVG 的 Python 脚本（Pillow + numpy）。

## 说明

- Before 来源：`validation/withdraw-v2/01-withdraw-page.png` 的 21:06 版本（`withdraw-header-before.png`）；after 页为基于该截图的合成设计稿。
- 已接入：素材复制到 Resources 后 `WithdrawView` 使用；`validation/withdraw-back-button/PASS.txt` 记录本地 Player 的精灵/缩放/点击断言；`validation/withdraw-v2/01-withdraw-page.png` 已更新为新按钮的 WebGL 实机截图。
- after 页把截图内原粉色按钮区用 Header 底色 `#392D92` 补齐后叠入新 108×108 素材；未改其它布局。
- 实现落点：`WithdrawView.BuildHeader()` 的 `btn_back`（节点名、位置、点击回调保持不变），
  已用本目录素材替换 `SP_RETURN` 并加 `PressScaleFeedback` 按压状态。

## 复用范围

1.0.23 起，Support 页面标题栏的 `btn_back` 也使用同一套新设计返回键（共用 `WithdrawUi.DesignBackButton`）。

已覆盖：WithdrawView、WithdrawFeeView、WithdrawWaitView、SupportView 四个页面的 `btn_back`（1.0.24 起全部调用 `WithdrawUi.DesignBackButton`）。
