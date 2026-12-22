# 按关卡发放通关奖励

通关结算使用 [ArrowLevelBouns.json](../Assets/Resources/Recovery/Data/ArrowLevelBouns.json) 的 `stageRewards`，数组第一个值对应第 1 关。前 8 关组成等差数列，每关减少 20；第 8 关及之后持续发放 5。前 5 关累计通关奖励为 525。

```json
"stageRewards": [145, 125, 105, 85, 65, 45, 25, 5]
```

| 关卡 | 通关奖励 | 累计通关奖励 | 从零开始、不领任务的模拟余额 |
| --- | --- | --- | --- |
| 1 | 145 | 145 | 160.00 |
| 2 | 125 | 270 | 289.00 |
| 3 | 105 | 375 | 396.50 |
| 4 | 85 | 460 | 484.80 |
| 5 | 65 | 525 | 553.80 |
| 6 | 45 | 570 | 602.70 |
| 7 | 25 | 595 | 630.90 |
| 8 | 5 | 600 | 642.20 |
| 9 及之后 | 5 | 每关增加 5 | 额外计入对应关卡的箭头奖励 |

每支箭头的奖励使用 `ArrowMoney.json`，当前全部 24 条 EachArrowMoney 已乘以 10，任务基础 Bonus 已乘以 50，固定奖励档位的 QuestBouns 同样乘以 50，第 1 关任务奖励为 75；计算继续使用余额区间的 `QuestBouns` / `IsFixed` 与任务表。原区间表的 `MinBouns` / `MaxBouns` 保留作来源数据，通关结算已改用 `stageRewards`。因此“第 8 关以后固定”指通关结算奖励；每关实际余额增量还包含箭头奖励和玩家主动领取的任务奖励。

旧存档保留现有进度、余额和领取记录，从当前关卡开始应用新通关奖励；不补发过去关卡的奖励。已生成的 1.0.15 APK 与 Mac Player 尚未重新构建，本次更新生效于项目源码与资源。

验证命令：

```sh
/Applications/Unity/Hub/Editor/2022.3.62f2/Unity.app/Contents/MacOS/Unity -batchmode -nographics -projectPath "$PWD" -quit -buildTarget WebGL -executeMethod RecoveryBuild.BuildWebGL -logFile "$PWD/validation/build-webgl.log"
```

Unity 编译通过，`RECOVERY_VERIFY_PASS 4901`。新增检查包括：真实关卡核心模型通关并累加箭头和通关奖励，第 5 关累计超过 500，奖励按等额递减至第 8 关，以及第 8、9、24、25、100、101、197、10000、int.MaxValue 关均发放 5。现有任务奖励、防重领取和存档备份恢复检查继续通过。

原始结果见 [阶段奖励模拟](../validation/stage-reward-results.csv)、[验证日志](../validation/build-webgl.log) 和 [核心断言清单](../validation/core-tests.txt)。本轮重新构建了 Unity WebGL，并在浏览器通过实际箭头点击完成第 1 关，确认结算弹窗显示 +$145.00；未做 Android 真机验证。
