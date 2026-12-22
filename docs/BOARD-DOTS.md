# 箭头底点与消除留痕

本次修改的是 Unity `ArrowCashReplica` 的棋盘视图，WebGL 使用同一份 C#。点位来自实际移动路径中的格子，按格子中心排列；不铺满整个矩形棋盘，也不使用随机点。

## 原包静态证据

原包：`../base.apk` 与 `../split_config.arm64_v8a.apk`。已有资源和 ARM64 反汇编在 `../base-analysis-20261130/evidence`。本次没有操作原包设备或请求业务服务器。

| 规则 | 原包方法与证据 |
| --- | --- |
| 对每个旧位置，若新有效位置中无距离小于等于 `max(cellSize*0.1,0.01)` 的位置，则创建留痕 | `24625-ArrowPieceView-PlayLeavingBottomFeedback.txt`，`0x1c82784–0x1c827c8` |
| 安全离场时启用留痕，碰撞回退路径关闭 | `23947-<ContinuousMoveCoroutine>d__95-MoveNext.txt`，`0x1c4eb24`、`0x1c4f52c–0x1c4f54c`；`23953-<SafeEscapeVisualCoroutine>d__96-MoveNext.txt`，`0x1c4fce8` |
| 每次格步动画启动前比较旧、新位置 | `24630-ArrowPieceView-PlaySmoothMove.txt`，`0x1c7a1e0`、`0x1c7a448`、`0x1c7a614` |
| 留痕交给棋盘持有，箭头回收后继续存在；同位置多次经过允许叠加 | `24626-ArrowPieceView-PlayBottomFeedbackAt.txt`；`24563-ArrowBoardView-PlayPersistentLeaveCircle.txt` |
| 新棋盘、重开清除所有留痕与动画 | `24550-ArrowBoardView-RefreshBoard.txt` → `24568-ArrowBoardView-ClearBoard.txt` → `24564-ArrowBoardView-ClearPersistentLeaveCircles.txt` |

元数据方法参数由 REA 再次核验，完整证据保存在 `validation/board-dots-rea-evidence.json`。方法参数视图 ID：`ev_20ac7591864b69493d956c702830e5213e70ad1babdf94c15b9cbc67b522822a`。本机新版解析器未能把原生模块唯一链接到元数据，行为结论使用本任务既有反汇编及同一原包资源交叉核对。

原 `Circle` sprite 为 32×32、PPU=100，直径 0.32 世界单位；原格子尺寸 1、间距 0.1。纹理已在工程 `Recovery/Textures/sharedassets1.assets_5` 中，保留其原始透明度。

- 箭头下面的底点采用资源颜色：白色、alpha 0.45。
- 消除留痕为黑色、alpha 从 0 淡入到 0.65，时长 0.14 秒，OutQuad。
- 缩放从 0.25 到 1.15（0.18 秒、OutBack），再到 0.7（0.08 秒、OutQuad）；最终不淡出。
- 点位于箭头下面；原 sortingOrder 为底点 -10、留痕 -9。复刻使用等价的 UI 绘制顺序。

外观来源：`unity/objects/sharedassets1.assets__22.bin` 的 offset68 sprite 引用、offset80 底色；`sharedassets1.assets/path9` Circle 声明；`unity/objects/level1__10.bin` 的 cellSize/spacing。动画常量来自 `24563` 与 `24623` 及原 ELF 对应只读数值。

## Unity 实现

`CellDotTrail.Build` 复用棋盘的离散移动规则，记录每一步离开的有效格子，包含箭头随后经过的棋盘内出口路径。格子坐标下，原包的位置容差比较等价于新旧格子的包含判断。任何会碰撞的路径返回空留痕计划；棋盘外的虚拟位置不产生点。

`BoardDotGraphic` 复用原圆点纹理及缩放/透明度参数。点位通过 `BoardGraphic.Pos` 转换，因此缩放与拖动后仍与格子对齐。独立 `BoardViewport` 同时裁剪点和箭头，点层不接收点击。换关时清空点与未完成的计划。

当前复刻把整支箭头的离场合为一段连续动画，本次按尾部移动的格子距离触发各步留痕，适配原包逐格启动的反馈时机。原 `RebuildBottomRenderers` 的白色底点参数可确认，但已保存主初始化链没有其直接调用；本次按用户要求在当前箭头格位下绘制该底层外观，不宣称初始化调用链完全相同。

验证涵盖弯曲箭头与出口路径、逐格时机、碰撞不留痕、棋盘外位置过滤、逻辑不被视图修改、已消除箭头的原路径恢复、动画参数、纹理、缩放拖动坐标和清空。构建及核心断言结果见 `validation/build-webgl.log` 与 `validation/core-tests.txt`。

本轮验证结果：Unity WebGL 构建成功（0 errors / 1 warning），核心/资源断言 4916 条通过。内置浏览器实测：第1关中间箭头消除后留下6个等距圆点；放大、拖动时点与棋盘同步；Settings → Restart 恢复全部箭头并清空旧点；重新消除可再次生成留点。
