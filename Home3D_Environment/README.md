# Home3D 环境源码 · R27d

Unity 6000.7.0f1。此目录保存家园环境的运行时代码、编辑器工具、着色器、对应的 Unity 元数据和包清单。

## 版本范围

- R25 环境代码包含住宅、交互、生态、天气和测试工具。
- R26b 在 HomeLifeIndoorLight 中平滑切换窗口反射补光。HomeRoomFinish26 在构建场景副本上调整玄关门把、洗衣区收口与灯具、客厅单椅及靠枕。原场景文件保持不变。
- 构建入口为 HomeEstateOpticsBuild.Build。室内调整依赖原始 Home3DEstate 场景中的命名节点和尺度。

- R27d 在 HomeRoomCraft27 中处理客厅和餐厅的织物、家具五金、窗边座位和灯具。与 HomeRoomFinish26 一起在构建副本中执行。HomeLifeIndoorLight 读取实际玄关壁灯的亮度，单独控制灯罩的发光材质。

## 对照与检查

使用 R26b 和 R27d 的独立运行包，在同一均衡画质下采集 1440 × 810 固定机位。日间为 12:30，夜间为 22:00。客厅使用 life-living-wide 和 life-living-evening，餐厅使用 life-dining 和 life-dining-night，玄关使用 j-entry-standing 和 j-entry-night。

构建时检查坐面、靠背和碰撞高度。住宅实机检查分别使用独立测试目录验证通行、灯具、生活交互、进餐和天气。游戏原图和本地回退文件不随源码发布。

## 本地依赖

这是公开源码快照，无法单独构建。场景、地形、模型、贴图、音频、材质、离线包 OfflineUPM 和项目其余设置留在本地工程。包清单含相对路径依赖。还原时需配套使用对应版本的本地资源和项目设置。

不包含玩家存档、角色工程、独立运行包、缓存和验收录像。
