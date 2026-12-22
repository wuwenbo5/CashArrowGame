# 本地真引擎逐关验收

本地Mac Player/Metal运行，通过Unity EventSystem的IPointerClickHandler按可见箭头头部坐标提交点击；结算通过ISubmitHandler提交Claim。未跳关、未强制胜利、未修改原关卡。选择顺序来自安全离场判定，但必须实际经过输入、动画、计数和结算，不能当作手动玩家体验验收。

首轮按正常时间完成1–20关，共358次箭头输入，HP保持3；状态记录在工作区validation/playthrough/results.txt。最终构建在工程validation/playthrough/复跑，测试模式timeScale=4，仅加速时间，正常启动仍为1。

逐关均记录EscapedCount==TotalCount、Won、HP及累计输入。1–20最低通关数量不等于100关均实机通过；全100关配置模型99关清空，第93关原数据阻塞保持。35关越界原样保留，尚未在Player中专项运行。

输入测试直接派发到BoardGraphic，尚不覆盖原生鼠标/触屏命中路由、连点竞争、横屏遮挡、各弹窗点击区域。音频17段真实载入，声音主观实听和完整动画时序对照尚未通过。
