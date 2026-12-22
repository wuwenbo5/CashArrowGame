# 原UI开发基线资源

来源为同目录base.apk及arm64 split，详见分析目录的全资源清单。复刻导入脚本tools/import_original.py保留来源对象ID。

- 19个UI预制体：原GameObject/RectTransform层级、锚点、尺寸、位置与活动状态；实例根缩放归1（原提现序列化237.53倍由原框架覆盖，不能直接作为实例显示缩放）；Image/Text/Button/Outline/布局组已重建。
- 167个Sprite：原rect、pivot、border与pixelsPerUnit；全量引擎创建校验通过。
- 206个非空Texture2D：ASTC使用所选Unity随附astcenc解码，RGBA4444/32/Alpha8逐字节转换，ImageMagick负责PNG导出。内建Cubemap格式34未移入UI；两张空动态Font Texture不当作静态图片迁移。
- 原字体Lilita One Rus从序列化Font中提取34616字节；原LegacyRuntime引用使用Unity内建LegacyRuntime。
- 17段原FSB5音频：使用Unity自带FMOD解压sample并读取PCM buffer，导出WAV；总时长92.988408s，与源metadata相符。见validation/audio-decoded.json。
- 100个原关卡JSON逐字节一致；35/93异常保持。经济/任务/语言原表均保存，语言切换尚未完整接入。

未完成：Spine组件、20个ParticleSystem、自定义本地化/自动排版组件、完整原动画曲线、全部页面业务。这些资源已登记，不以导入数量宣称功能完整。


1.0.2新增MoneyFlyView运行接入原Sprite 31ea4fcce798a2f4b896a050b767cfa7_2（jpg_money），对应原MoneyFlyEffect默认依赖；没有新增离线位图。7钞票、2秒奖励文本与目标余额脉冲由UGUI生成，原DOTween曲线仍未完整恢复。
