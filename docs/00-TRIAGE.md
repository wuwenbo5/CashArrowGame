# 目标技术栈

原包Unity2022.3.62f3c1、IL2CPP/arm64、C#。用户选择本机目录2022.3.62f2；实际运行日志与ProjectVersion确认2022.3.62f2c1（92e6e6be66dc），同为China Unity 2022.3 release分支。没有迁移Cocos或TypeScript。

Editor: /Applications/Unity/Hub/Editor/2022.3.62f2/Unity.app/Contents/MacOS/Unity。

原包数据/metadata不能恢复原C#源码；本工程C#为依据规格独立实现。目录通过fresh_run绑定同一主包，复用同任务分析证据；不复制其他任务工程。Mac本地构建采用Mono；Android目标已设置IL2CPP/arm64，但尚未构建或签名。

版本替代已取得用户决定；静态回归、原UI精确尺寸导入和真实Metal运行验证分别记录，不能据此称与原包版本完全相同。
