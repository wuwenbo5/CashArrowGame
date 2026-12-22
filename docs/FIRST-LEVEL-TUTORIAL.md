# 第一关点击引导

进入第一关时显示原包的手势动画和底部 `Tap to clear arrows` 提示。协议提示尚未完成时不创建玩法或引导；用户正常点击 Continue 后，随第一关一起显示。

第一次在任意未消除箭头上按下鼠标左键或触摸时，立即隐藏手势，原本的抬起点击继续消除箭头。点击空白、任务、设置等操作不会被当作箭头点击。提示框和手势都不拦截 UI 输入，不强制用户按指定顺序操作。底部文字在手势隐藏后仍然保留；进入第二关或更后关卡时收起整个第一关引导。重新载入第一关会恢复手势，不额外写入一次性引导完成标志。

## 实现与资源

- `Assets/Scripts/View/FirstLevelTutorial.cs`：复用原 `uitutorialpanel`，管理第一关显示与首次箭头按下后的隐藏。
- `Assets/Scripts/View/TutorialHandGraphic.cs`：按原 Spine 单骨骼网格、旋转和形变关键帧重放 `guide3`，两秒循环，速度1。
- `Assets/Resources/Recovery/Data/TutorialHand.json`：原动画的顶点、UV、三角形、旋转和形变数据。
- `Assets/Resources/Recovery/Textures/TutorialHand.png`：从原 atlas 还原的252×183逻辑纹理，网格以外的 atlas 边缘不参与绘制。
- 文案、背景、位置和字体：`Assets/Resources/Recovery/original-ui.json → panels[name=uitutorialpanel]`，背景位于底部中心 `(0,390)`，尺寸732×185，原字体70号。
- `BoardGraphic` 共用箭头命中计算处理 PointerDown 与 Click；`GameApp` 在有效玩法输入时通知引导，弹窗和暂停期间不处理引导按下事件。

## 原包依据与边界

静态证据来自同任务的 `../base-analysis-20261130`，未操作原手机或原业务服务。

- `evidence/metadata.json`，Evidence `ev_0429c649cfd2b7ed3e82a25362e3b5ada0d54fa6c202253f6b8017ab51bc9ff5`：`UITutorialPanel` 字段包含 `m_goGuide` 与 `_guideHidden`。
- `evidence/disassembly/20645-ProcedureInGame-OnStateEnter.txt`，`0x1bc9a88–0x1bc9b48`：进入游戏时读取保存的关卡，仅第一关执行额外 UI 打开分支。该分支的泛型 UI 类型没有在此单独解析；结合包内 `UITutorialPanel` 及用户提供的第一关截图确定用途。
- `24416-UITutorialPanel-OnRefresh.txt`，`0x1c6e400` 起：重置 `_guideHidden` 并激活手势对象。
- `24417-UITutorialPanel-OnUpdate.txt`，`0x1c6e490–0x1c6e504`：首次箭头按下时置 `_guideHidden=true`，只对手势对象 `SetActive(false)`。
- `24418-UITutorialPanel-IsFirstPointerDownOnArrow.txt`：鼠标按下及 TouchPhase.Began 分支；`24419-UITutorialPanel-IsScreenPositionOverArrow.txt`：检查箭头对象命中。
- `evidence/unity/textassets/1bebe3f305dc96b40acfec892fb18991__1.txt`：原骨骼动画；`748565712657393469fb7f79eeeeef00__1.txt`：原 atlas。
- `evidence/unity/objects/5f54d8e2785d369468a89d06c5768792__15.bin`：手势组件配置为 `guide3`、循环、速度1。

原引导全面板关闭的具体 UIManager 调用点尚未从静态调用中单独解析。本实现把全面板生命周期限定到当前第一关，在载入其他关卡时收起，避免引导残留。

## 验证

`RecoveryBuild.Verify` 覆盖第一关显示、原文案/字体/背景尺寸、动画纹理及网格、循环连续性、空白处按下不隐藏、箭头按下先隐藏手势而不提前消除、正常点击消除、文字保留、第一关重开恢复、第二关及后续关卡关闭，以及引导位于既有主界面背景之上。这些核心检查使用独立内存对象，不修改用户协议同意状态或实际玩法存档。

最终 WebGL 构建成功，0 errors / 1 warning，4972条核心/资源断言通过。实际浏览器 `http://127.0.0.1:8099/` 已确认手势摆动与形变、原提示框和文字正常显示；点击空白保留手势，点击中间箭头后正常消除且手势消失、文字保留；设置页 Restart 后恢复3/3箭头与手势。浏览器控制台无错误。浏览器检查使用已有同意状态，没有代点 Continue；消除测试正常记入本地游戏奖励。第二关关闭由核心检查覆盖，本次未在浏览器推进至第二关，也未验证 Android 运行时。

构建使用隔离副本避开并发 Unity 锁，源文件快照见 `validation/tutorial-build-source.json`，结果见 `validation/tutorial-webgl-build-summary.json`、`validation/tutorial-core-tests.txt`、`validation/tutorial-ui-results.json`。构建后另一个任务继续调整了 SupportView 的标签排版；本预览使用已验证的构建快照，当前源工程中的该并行修改保留，未覆盖。引导和玩法接入代码与快照一致。
