# 支付失败挽留弹窗

原生收银台返回明确失败`fail / failed / error`时，保留`WithdrawWaitView`支付等待页与原余额，排队展示`PaymentRetentionPopup`。从已打开收银台取消返回也触发挽留；没有收银台上下文的取消回调不触发。下单接口或商品请求错误继续使用原有错误提示。

弹窗只在应用回到前台且原支付页仍然可见时展示。遵守启动配置`whetherRetain`：明确false时取消待展示弹窗；展示期间远程关闭开关或出现更新提示，也会关闭弹窗。等待期间不遮挡原生收银台。失败状态不会扣除金币。

同一支付尝试只接受一次失败挽留，重复原生回调不会再次弹出；用户主动发起新的支付尝试时重置此标记。成功回调会关闭挽留并继续现有成功处理。弹窗是支付页的子层，`GameApp.Modal`仍指向支付页，因此后续原生结果能够正确送达。离开支付页时子弹窗随页面清理。

## 文案与交互

配置：`Assets/Resources/Recovery/Data/PaymentRetention.json`。

- 徽标：KEEP YOUR PROGRESS GOING
- 标题：A fresh try, a new chance!
- 提示：This payment didn't go through. Your game balance is unchanged.
- 鼓励：You can take the next step when you're ready.
- 引导：Review your payment details or choose another method, then try again.
- 主按钮：Review Payment Options
- 次按钮：Not now，并提供X关闭。

金额展示为本次申请提现金额，使用当前国家货币显示规则；不与平台费金额混用。主按钮关闭遮罩、回到原支付方式列表，提示用户选择后再点击Pay Now；不会自动重试、创建订单、重新打开收银台或扣除余额。页底保留确认金额与费用的提示，不承诺支付后必然到账。当前文案为英文，与现有界面一致。

## 事件

展示：`pageCode=PaymentRetentionPopup`、`fromSource=CashWait`。

按钮：`PaymentRetentionPopup_Review Payment Options`、`PaymentRetentionPopup_Not now`、`PaymentRetentionPopup_Close payment reminder`。主按钮回到支付方式列表后记录`CashWait`曝光，来源`PaymentRetentionPopup`、type=1。复用现有UI事件服务与userCode规则。

## 验证

`PaymentRetentionVerification`使用隔离界面验证失败/取消区别、余额不变、远程开关、重复失败去重、页面保留、按钮行为、事件参数及关闭入口。`--verify-withdraw-pay`通过注入支付结果验证真实Unity界面，在540×960与360×640截图，确认主按钮不会下单、重复失败不弹、成功结果仍正常处理。此验证不打开真实收银台、不提交订单；使用隔离QA存档。

结果：`validation/payment-retention-results.json`，截图：`validation/payment-retention/`。

### 本次结果

核心/资源断言5227条通过，本功能新增12条。真实Unity Player在540×960、360×640验证通过；注入失败后截图、点击Review Payment Options关闭、重复失败不重弹，成功回调仍进入提现成功流程。未提交真实订单或打开收银台。

WebGL构建成功，0 errors / 1 warning，已更新本地8099。此次未重建Android APK或覆盖安装真机；设备上的旧包尚不含此功能。截图与PASS记录见`validation/payment-retention/`。

真机排查：设备日志确认后端下发`whetherRetain=false`且此次原生结果为cancel，故未显示。按用户确认继续受后端开关控制；已补齐收银台取消返回触发逻辑，明确false仍不展示。需后端开启为true并重启游戏重新获取配置。
