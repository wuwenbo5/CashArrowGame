# 超过500金币的提现引导

原始游戏余额严格大于500、服务端`showBtnFlag=true`时，首次在空闲游戏主界面展示。恰好500不展示，不按国家展示倍率判断。旧存档缺少标记时仍可触发，原本已超过500的存档在进入可用主界面后也会展示。

`WithdrawalGuideController`独立在LateUpdate检查，不改变奖励计算。箭头移动、奖励飞行动画、结算/失败、已有业务弹窗、更新提示、后台或横屏期间等待；恢复空闲后展示。提现开关被关闭或出现更新提示时关闭正在显示的引导。

展示后保存`SaveData.withdrawGuideShown=true`，同一存档只展示一次。点击关闭、Keep playing或返回键不会立即重复弹出；返回提现页后也不会重复。旧协议、提现入口与金额规则保持原有流程。

界面为紫金里程碑风格：金币图标与星光、金色MILESTONE REACHED标识、Amazing progress!鼓励文案、当前余额大字高亮、绿色Go to Withdraw主按钮及轻微呼吸反馈。所有金额使用与HUD相同的国家货币格式和展示倍率；余额明确标注为YOUR GAME BALANCE。底部提示在后续页面查看申请条件及费用，不承诺即时到账或免条件领取。

主按钮直接打开现有`WithdrawView`，不自动提交提现、创建订单或打开收银台。提供Keep playing及X关闭入口。点击继续受服务端提现开关与强制更新阻挡，避免通过弹窗绕过入口控制。

页面曝光编码为`WithdrawPopup`，来源GameScene；点击编码为`WithdrawPopup_Go to Withdraw`、`WithdrawPopup_Keep playing`、`WithdrawPopup_Close`。进入提现页时，CashView曝光来源会识别为WithdrawPopup。

## 配置位置

- `Assets/Resources/Recovery/Data/WithdrawalGuide.json`：标题、徽标、鼓励文案、余额标签、按钮与条件提示。
- `Assets/Scripts/Core/WithdrawalGuideRules.cs`：阈值与首次触发规则。
- `Assets/Scripts/View/WithdrawalGuideView.cs`：弹窗UI、动画与空闲主界面调度。
- `Assets/Scripts/Core/LocalSystems.cs`：存档字段`withdrawGuideShown`。

当前文案为英文，与现有主界面一致。里程碑文案中的`{0}`自动替换成国家格式化后的500金币门槛。

## 验证

`WithdrawalGuideVerification`验证严格阈值、无效金额、远程开关、首次展示标记兼容与持久化、金额格式、按钮/曝光、导航去重。`--verify-withdraw-guide`使用隔离QA存档验证真实Unity界面：恰好500不弹、动画时等待、超过500触发、按钮进入真实提现页、返回不重复、关闭不重复、已有弹窗延后与远程开关控制，并截图540×960和360×640。此验证禁用SDK及真实统计，且不提交支付。

构建与运行结果：`validation/withdraw-guide-results.json`；截图：`validation/withdraw-guide/`。

### 本次结果

- 核心/资源断言5141条通过，本功能新增12条；Unity Player真实界面的自动化运行通过。
- WebGL构建成功（0 errors / 1 warning），已发布到本地8099预览。浏览器现有存档553.80金币，在普通更新提示关闭后自动出现提现引导，金额与HUD一致；预览保留在弹窗界面。
- 浏览器观察到已有首页登记未返回有效userCode的后端警告；引导显示不依赖该请求成功。没有提交支付、订单或反馈。
- 540×960和360×640截图已检查，真实提现页导航截图已保存。测试使用隔离QA存档，没有更改正常游戏余额或奖励配置。
- 最终Mac运行验证仅补充了截图前刷新HUD的测试代码，运行功能与WebGL构建相同。此次未生成Android APK；Unity源工程已包含新弹窗。
