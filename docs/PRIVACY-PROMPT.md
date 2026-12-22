# 首次启动协议提示

Unity `GameApp.Awake` 先创建 Canvas 与输入系统。尚未同意时只显示原包启动背景和协议提示；游戏主界面、棋盘、音频与存档加载在用户点击 Continue 后启动。已同意时直接进入游戏。

## 界面与配置

文案、链接和按钮文字在 `Assets/Resources/Recovery/Data/PrivacyPrompt.json`：

```text
Please review our "Privacy Policy" before playing. Tap "Continue" to accept and start.
```

蓝色带下划线的 Privacy Policy 是独立可点击链接，URL 沿用原包：
`https://sites.google.com/view/arrowcashwithdrawgame`。

启动画面复用包内 `uilaunchloadingpanel`：原 Arrow Cash Logo、原进度条 Sprite、原字体、Loading... 与 0%。`LaunchGradient` 补上导出 UI 中尚未渲染的原紫色渐变。协议面板按截图的原生对话框比例绘制，宽930、高410（1080宽设计坐标），只有正文、链接、分隔线和 Continue，没有标题、拒绝按钮或勾选框。

点击外部或按返回键不会关闭提示。链接不会写入同意状态；Continue 先保存同意状态，再继续启动，同一面板的回调只执行一次。

## 状态保存

- Unity 原生平台使用本项目 PlayerPrefs 的 `privacy_agreed`，默认0，同意后1并立即保存。
- WebGL 额外写入同源 localStorage 的 `ArrowReplica.privacy_agreed`，下次刷新先读这个标记；浏览器存储不可用时回退 PlayerPrefs。
- 这些是本地复刻应用自己的状态，不读取原应用的 SharedPreferences。
- 自动化玩法验证参数使用独立验证流程跳过提示，不写入真实用户同意状态。

当前 Unity 跨平台实现通过 `Application.OpenURL` 在浏览器打开政策链接。原 Android 包是内嵌 WebView，此处未引入原 SDK 或额外 WebView 插件。

## 原包证据

对象：同任务的原始 `base.apk`。本次没有操作手机、访问政策页面或运行原业务服务。

- `evidence/ab-full-20261216/privacy-local-gate.source.txt`：`MainActivity.ShowPrivacy()` 读 `privacy_agreed`，默认 false。
- 原 `LocalStorage.Get(Context)` 使用 `game_prefs` SharedPreferences；`SetBoolean` 用 `putBoolean(...).apply()`。
- `PrivacyDialog.lambda$show$1`，原 `classes4.dex` code_item `0x2fe904`：正文、`setCancelable(false)`、仅一个 PositiveButton Continue。
- `PrivacyDialog.lambda$show$0`，code_item `0x2fe8d4`：写入 true 后执行启动回调。
- 原 `assets/config.json → Privacy.privacyPolicyUrl`：上述链接，`userAgreementUrl` 为空。
- 原 `uilaunchloadingpanel` 7个节点、Logo和进度条纹理已在当前资源映射中。渐变颜色来自原 `27a4151549f9b2d4b999b18bffab1140__28.bin` 的 top/bottom RGBA。

## 验证范围

核心回归检查首次/已同意分支、原正文、URL、蓝色下划线、面板比例、0%进度、原启动渐变，以及隔离回调的防重复执行。WebGL存储插件通过内存模拟存储验证首次未同意、保存、重载后保留和不可用时回退，共4项；未代替用户记录同意。

最终 WebGL 构建成功，0 errors / 1 warning；4953条核心/资源断言通过，4项隔离存储检查通过。结果见 `validation/privacy-webgl-build-summary.json`、`validation/privacy-core-tests.txt`、`validation/privacy-storage-tests.json`。

启动状态使用独立的 GameplayStarted 标记：Unity 会反序列化公开的 SaveData 字段，不能用 Save 非空判断主界面和音频已经初始化。等待协议时不更新玩法、不写玩法存档、不访问未创建的音频组件；已加入对应回归。

为避开同工程的并发构建，最终 WebGL 验证使用隔离副本。源文件指纹与目录记录在 `validation/privacy-isolated-build.json`，日志为 `validation/build-webgl-privacy-isolated.log`。

最终发布后已在内置浏览器重新加载验证：`http://localhost:8099/` 的全新访问显示原启动画面与协议提示，点击面板外和按 Escape 后仍保持显示，控制台无错误。`http://127.0.0.1:8099/` 已有状态的访问进入游戏且无错误。两者属于不同浏览器源；测试没有清除或修改用户的同意状态，也没有点击 Continue 或访问政策链接。Continue 回调、保存与重载行为由上述隔离测试覆盖；本次未验证 Android 运行时。
