# Android测试包 1.0.1（2）

用户已选择生成Android调试签名测试APK；固定签名文件存在，但未配置口令，未使用它。本次不生成AAB、不上传或发布。

包名local.arrowlogic.replica；Unity2022.3.62f2c1/C#；IL2CPP/arm64，minSDK24、targetSDK36。保留原UI的本地开发基线，服务不可用，不操作手机。

本轮完善：每日/生涯筛选及独立当天通关数，跨天重置仅清每日领取，任务余额分段奖励及领取防重，奖励音连击和原6色高亮，重新开关清道具路线/连击/缩放，独立存档临时文件+备份恢复，后台计时暂停。未知原行为仍见分析文档，不声称完整原版还原。

图标：沿原UI紫色系，使用本地ImageMagick7.1.2-36绘制简明白色折线箭头，避免引擎默认图标或原品牌标记；命令tools/create_launcher.sh。UI UX Pro Max检索结果与launcher不匹配，采用已读取Quick Reference的小尺寸简洁图形原则，未套用无关检索建议。游戏内部UI不换皮。


## 规则证据与本轮实现

- 任务每日重置：QuestSystem.ResetDailyIfNeeded（method24002），IsDaily字段控制清除范围；本地保存dailyPasses/dailyAds，与累计分开。
- 任务奖励：UIQuestRewardPanel.CalcBonus（24327）stage1 NoAd=1.5；其余余额段IsFixed=true取QuestBouns，否则QuestConfig.Bonus×QuestBouns。未接入广告加倍。
- 连击：UpdateRewardCombo（23886）2秒含边界、半音公式上限12；UpdateSafeEscapeCombo（23888）5秒含边界、从第三次起6色；静态构造23919中6个RGBA常量已逐地址核对。
- 存档备份/原子替换、无效数值归一化是本工程的防损坏实现选择，并非声明恢复了原版磁盘格式；不读写原包存档。
- 广告任务保留配置且不增加伪造进度；无可用服务时道具不足/复活仍报告不可用。

4804条编辑器断言已通过；本地Metal Player再次通过前20关358次输入。Android已构建成功；包结构/签名检查见validation/android/verification.json。


## 交付边界

本包为调试签名、debuggable的本地测试APK，独立包名，不是商店发布版；没有AAB。本轮未安装或启动手机（沿用用户停止手机操作要求），Android运行时、触屏、音频实听尚未验证。Mac Player输入回归不能等同Android实机验收。

Android BuildPipeline摘要totalSize包含原生调试附属文件，实际APK字节数与SHA256以output/1.0.1/build-info.json为准。

服务禁用、原UI开发基线、未完成Spine/粒子/精确时序等限制继续保留。不能称全量原版复刻或上线成品。

最终APK大小33,006,558字节（约31.48 MiB），SHA-256 `988bc9c4793f0459a96e563df514bb76fb721869d08b1653a2b18d545c15a013`。签名与结构11/11通过；构建0 errors、15 warnings，完整原始日志保留。
