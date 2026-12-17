# 04 · 家园资产与修补台账

## 范围与可信度

根目录全树含忽略文件未发现 ProjectVersion.txt、Unity 场景、Prefab、独立 Mesh、.mat、.asset、FBX、GLB、GLTF、OBJ 或 Blend 模型。无法给出 Unity 版本、GUID、URP/HDRP 或 Unity 面数。实际场景为 web/house/official/static/three.html，加上 index.html 平面回退。下文短路径均在该 static 目录。three-app.js 1566、1613 有旧 MODEL_MAP / GLTFLoader，启动 3125–3140 走 buildFurniture、静态合批和程序装饰，没有找到加载外部家具的有效调用。

按 desktop/test-room.cjs 的思路，在内存模拟本地 plan 请求执行 route.js 与 chaoxi-bridge.js，使用原始 ../plan.json 的 12 条与桥接后 33 条对照。桥接 99–178 改写布局、扩建、增加生活阳台。坐标为平面 x,z,宽,深，中心点归房，玄关与客厅重合。S 为可近看成品，A 为基本可保留，B 为需精修，C 为主体需重做。按源码结构及历史预览初评，缺陷含待复核风险，没有实机逐件验收。全表本次三角面变化均为 0，末级同初级，未测原始分件面数，合批后不能按对象数量倒推。

| 房间 | 键 | 矩形 | 地面 | 家具数 |
| --- | --- | --- | --- | --- |
| 客厅 | living | 4.2, 0, 8.4, 5.6 | wood | 6 |
| 厨房 | kitchen | 12.6, 5.6, 4.2, 5.6 | tile | 4 |
| 卧室 | her_room | 0, 5.6, 7, 5.6 | wood | 6 |
| 书房 | dad_room | 7, 5.6, 5.6, 5.6 | wood | 5 |
| 卫生间 | toilet | 0, 0, 4.2, 5.6 | tile | 3 |
| 阳台 | balcony | 12.6, 0, 4.2, 2.8 | tile | 5 |
| 玄关 | hall | 4.2, 0, 4.2, 0.84 | wood | 0 |
| 生活阳台 | laundry | 12.6, 2.8, 4.2, 2.8 | tile | 4 |

## 逐件家具

F 为展开后的 1 起索引，路径列为 three-app.js / craft.js 行号。I 指 interior.js，最后四项在 1216 跳过常规建模，按生活阳台原点独立创建。洁具另见 plumbing.js 5–126。盆栽走统一 finishFurniture 调用与 craft 分支。外部表示建议由用户提供授权风格化模型，保留现有交互和锚点。其余建议工程直接修补。

| 房间 | 序 | 物件 | 占地 | 朝向 | 路径 | 级 | 缺陷或检查点 | 建议 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 厨房 | F7 | 冰箱 fridge | 15.7248, 10.136, 0.896, 0.896 | 3.1416 rad | 1328/330 | C | 主体近箱体，门封层次少 | 外部电器 |
| 厨房 | F8 | 灶台 stove | 14.5936, 10.2816, 1.064, 0.7616 | 3.1416 rad | 1445/395 | B | 锅盖动画与台面分离 | 检查开合净空 |
| 厨房 | F23 | 厨台 counter | 12.7792, 8.232, 0.8176, 2.6096 | 0 rad | 1325/404 | C | 基体简化且与水槽重叠 | 做真实开孔 |
| 厨房 | F24 | 水槽 sink | 12.8016, 8.624, 0.7616, 0.896 | 0 rad | 1379/— | B | 与台面共占地 | 检查深度与法线 |
| 客厅 | F1 | 沙发 sofa | 9.5424, 0.9184, 1.2544, 3.2256 | left | 1235/291 | B | 滚边与坐垫重复，缺受压褶皱 | 外部软包 |
| 客厅 | F2 | 电视 tv | 4.4688, 1.7808, 0.56, 1.5008 | 0 rad | 1399/368 | A | 屏幕平面反射有限 | 校准反射 |
| 客厅 | F3 | 茶几 coffee | 6.9216, 1.736, 1.12, 1.6352 | 0 rad | 1458/357 | B | 杯具固定偏移，小桌边缘需复核 | 按桌宽定位 |
| 客厅 | F13 | 地毯 rug | 6.02, 1.89, 5.18, 3.08 | 0 rad | 1439/342 | A | 近景边缘偏薄 | 调绒面和贴地偏移 |
| 客厅 | F16 | 盆栽 plant | 5.712, 3.8752, 0.8288, 0.8288 | 0 rad | 1529/217 | B | 叶簇同源，已限冠幅，仍需核靠墙摆幅 | 外部植栽 |
| 客厅 | F29 | 立灯 lamp | 11.8272, 0.3612, 0.3136, 0.3136 | 0 rad | 1415/458 | A | 灯罩与照明分离 | 对齐发光面 |
| 生活阳台 | F30 | 洗衣机 washer | 12.73, 3.15, 0.77, 0.76 | 0 rad | I99 | B | 滚筒近景需核玻璃深度 | 外部电器 |
| 生活阳台 | F31 | 收纳 linen | 12.73, 3.97, 0.77, 1.27 | 0 rad | I99 | B | 层板与织物齐整 | 增加折边 |
| 生活阳台 | F32 | 花架 flowers | 16.19, 3.28, 0.46, 1.82 | 0 rad | I99 | B | 靠窗枝叶与窗帘距离小 | 核摆幅 |
| 生活阳台 | F33 | 晾晒架 dryer | 15.53, 3.27, 0.53, 1.83 | 0 rad | I99 | B | 布料与支架存在动态交叉风险 | 限制摆幅 |
| 书房 | F12 | 书架 shelf | 8.8144, 10.4384, 2.408, 0.6048 | 3.1416 rad | 1303/376 | B | 隔板书脊重复 | 错落厚度 |
| 书房 | F15 | 地毯 rug | 8.68, 7.35, 2.8, 2.52 | 0 rad | 1439/342 | A | 近景边缘偏薄 | 调绒面和贴地偏移 |
| 书房 | F18 | 盆栽 plant | 11.4016, 9.7664, 0.8064, 0.8064 | 0 rad | 1529/217 | B | 叶簇同源，已限冠幅，仍需核靠墙摆幅 | 外部植栽 |
| 书房 | F21 | 桌 table | 7.4928, 6.1376, 2.0272, 0.9632 | 0 rad | 1264/357 | B | 配件共享茶几逻辑 | 校核手位 |
| 书房 | F22 | 椅 chair | 8.1984, 7.336, 0.616, 0.616 | 3.1416 rad | 1291/391 | B | 靠背曲率单一 | 细化榫接与坐高 |
| 卫生间 | F9 | 坐便 toilet | 0.8064, 0.1344, 0.784, 0.896 | 0 rad | 1379/455 | B | 回转截面近似瓷体 | 外部洁具 |
| 卫生间 | F10 | 洗面台 vanity | 2.4192, 0.1344, 1.008, 0.6272 | 0 rad | 1379/422 | B | 龙头与盆需核落点 | 对齐水线 |
| 卫生间 | F28 | 浴缸 tub | 0.672, 3.8346, 2.016, 0.9968 | 0 rad | 1379/436 | B | 盆沿截面规则，水面与内壁需核 | 外部浴缸 |
| 卧室 | F4 | 床 bed | 0.6944, 6.9888, 2.5536, 2.4416 | 0 rad | 1230/249 | B | 床品轮廓规律，缺堆叠厚度 | 外部床品 |
| 卧室 | F5 | 书桌 desk | 4.8944, 6.8992, 1.8144, 0.8848 | 0 rad | 1264/347 | B | 与餐桌共用基础体 | 补线槽和封边 |
| 卧室 | F6 | 椅 chair | 5.4992, 7.9968, 0.6048, 0.6048 | 3.1416 rad | 1291/391 | B | 靠背曲率单一 | 细化榫接与坐高 |
| 卧室 | F14 | 地毯 rug | 1.68, 9.45, 3.43, 1.316 | 0 rad | 1439/342 | A | 近景边缘偏薄 | 调绒面和贴地偏移 |
| 卧室 | F17 | 盆栽 plant | 0.4872, 10.1304, 0.7728, 0.7728 | 0 rad | 1529/217 | B | 叶簇同源，已限冠幅，仍需核靠墙摆幅 | 外部植栽 |
| 卧室 | F25 | 矮柜 cabinet | 0.3136, 5.7456, 1.2768, 0.6272 | 0 rad | 1317/336 | B | 活动抽屉超出静态包围 | 更新碰撞 |
| 阳台 | F11 | 盆栽 plant | 15.8872, 0.2408, 0.728, 0.728 | 0 rad | 1529/217 | B | 叶簇同源，已限冠幅，仍需核靠墙摆幅 | 外部植栽 |
| 阳台 | F19 | 盆栽 plant | 15.0192, 1.904, 0.7168, 0.7168 | 0 rad | 1529/217 | B | 叶簇同源，已限冠幅，仍需核靠墙摆幅 | 外部植栽 |
| 阳台 | F20 | 盆栽 plant | 12.8632, 0.4939, 0.6384, 0.6384 | 0 rad | 1529/217 | B | 叶簇同源，已限冠幅，仍需核靠墙摆幅 | 外部植栽 |
| 阳台 | F26 | 茶几 coffee | 13.545, 0.7742, 0.84, 0.5936 | 0 rad | 1458/357 | B | 杯具固定偏移，小桌边缘需复核 | 按桌宽定位 |
| 阳台 | F27 | 椅 chair | 14.6244, 0.63, 0.5152, 0.56 | -1.5708 rad | 1291/391 | B | 靠背曲率单一 | 细化榫接与坐高 |

## 开口与独立阻挡体

| 类型 | 归属或坐标 | 参数 | 等级与动作 |
| --- | --- | --- | --- |
| 窗 W1 | 阳台 | 12.6, 0 → 14, 0 big | B 校验框扇、帘布极限 |
| 窗 W2 | 书房 | 7, 11.2 → 8.4, 11.2 big | B 校验框扇、帘布极限 |
| 窗 W3 | 卧室 | 0, 8.4 → 0, 9.8 small | B 校验框扇、帘布极限 |
| 窗 W4 | 生活阳台 | 16.8, 3.136 → 16.8, 5.264 big | B 校验框扇、帘布极限 |
| 门 D1 | her_room | 4.2, 5.6, 1.26 h 通口 | B 核净宽和转轴 |
| 门 D2 | dad_room | 9.8, 5.6, 1.26 h 通口 | B 核净宽和转轴 |
| 门 D3 | kitchen | 12.6, 6.44, 1.26 v 通口 | B 核净宽和转轴 |
| 门 D4 | toilet | 2.1, 5.6, 1.12 h 通口 | B 核净宽和转轴 |
| 门 D5 | balcony | 12.6, 1.008, 1.12 v 通口 | B 核净宽和转轴 |
| 门 D6 | hall | 5.67, 0, 1.12 h 通口 | B 核净宽和转轴 |
| 门 D7 | laundry | 14.042, 2.8, 1.288 h 通口 | B 核净宽和转轴 |
| 门 D8 | laundry | 14.042, 5.6, 1.288 h 通口 | B 核净宽和转轴 |
| 阻挡 O1 | 卧室 | 3.2704, 7.1456, 0.4704, 0.4704 | B 校准角色半径 |
| 阻挡 O2 | — | -2.24, -4.2, 3.584, 1.2096 | B 校准角色半径 |
| 阻挡 O3 | — | 12.6112, -4.48, 3.4496, 1.456 | B 校准角色半径 |
| 阻挡 O4 | — | 2.24, -4.368, 0.896, 0.896 | B 校准角色半径 |
| 阻挡 O5 | — | 7.448, -4.032, 0.448, 0.448 | B 校准角色半径 |
| 阻挡 O6 | — | 10.024, -4.032, 0.448, 0.448 | B 校准角色半径 |
| 阻挡 O7 | 厨房 | 15.68, 9.33, 0.99, 0.88 | B 校准角色半径 |
| 阻挡 O8 | 卫生间 | 0, 1.73, 0.38, 1.24 | B 校准角色半径 |

## 结构与非家具资产

| 范围 | 源码 | 级 | 风险与处理 |
| --- | --- | --- | --- |
| 全屋地面 | three-app 413–498、837 | B | 纹理重复，核拼缝、木纹方向及毯边深度 |
| 墙体、踢脚线 | three-app 895、971 + craft 167 | B | 分段接缝和转角，查淡出与穿墙 |
| 顶面灯槽 | three-app 940–970 | A | 保留封顶，核第一人称切换漏光 |
| 门套窗框 | three-app 1032、1080 + craft 185、202 | B | 核玻璃排序、门框倒角及通口 |
| 窗帘 | interior 17–98 | B | 程序褶皱周期性，限摆幅避免碰花架 |
| 卫生间毛巾、瓶罐、水 | craft 65、plumbing 17 | B | 织物厚度和透明水面排序，先修交界 |
| 厨房餐具与备餐 | craft 108 | B | 固定摆放，按台面边界重新约束 |
| 客厅、卧室、书房软装与壁画 | craft 136、three-app 577–667、3133–44 | B | 固定点位和相框，核扩建后贴墙距离 |
| 玄关 | three-app 837、1080 | B | 狭长重叠区，优先保通行 |
| 庭院树、灌木、花草 | garden 69–285 | B | 批次轮廓及叶片重复，外部树冠分级模型，保留批处理 |
| 庭院秋千、花树、灯、浇花 | garden 286–500 | B | 独立点击盒，核摆动包络与视距裁切 |
| 角色 Sprite 与帧贴图 | three-app 2016–2061、pet.js | B | 近处平面占屏，工程修补见 05 |
| 共享材质与光照 | three-app 143–385 | B | 阴影与透明材质成本，按日夜和镜位复测 |

## 附加摆件和非活动分支

| 空间 | 部件 | 来源 | 评级与检查 |
| --- | --- | --- | --- |
| 卧室 | 床头柜、小灯、壁钟、床侧双灯 | three-app.js 1674、1836–1868 | B 复核灯臂悬挑、墙距及床边通行 |
| 卧室 | 画框与海岸图 | craft.js 156 | A 保留，检查朝向 |
| 厨房 | 吊柜、四扇面板、灯带、砧板与器皿 | three-app.js 1702、1874 | B 检查上柜与下柜同向、板面接触 |
| 厨房 | 地垫与早餐架 | craft.js 109、116 | B 保持生活阳台出口通畅 |
| 卫生间 | 毛巾杆、毛巾、地垫、置物细节 | three-app.js 1878、craft.js 65 | B 厚度和支撑点需细化 |
| 玄关 | 挂钩、钥匙和信件架 | craft.js 137 | A 复核开门净高 |
| 书房 | 窄书托 | craft.js 147 | A 检查椅背活动空间 |
| 客厅 | 相框和人物图 | three-app.js 3140–3144 | A 查正反面及墙面闪烁 |
| 旧外景 | 夜空、街道、楼群、路灯 | three-app.js 1725–1835 | 未见启动调用，不给现用花园计级 |
| 未实例化 | wardrobe、rack、microwave、water、monitor、rail、shower、towel | three-app.js 1303–1489 | 仅有分支，无对应 plan 条目，不纳入 33 件 |

## 实际建模、材质、纹理与灯光创建点

每行按文件、符号聚合全部静态命中行。包括未启用分支、共享工厂调用，排除 vendor 内部实现。一个创建点可对应多个运行对象。纹理以 Canvas、材质工厂、视频帧和动态 URL 为主，历史相册内容无固定清单。家园目录文件贴图和视频逐一见 03，另有 web/her-temp.webp。等级沿用上方所属实例或共享项。

| 脚本 | 构造或工厂 | 源行 |
| --- | --- | --- |
| three-app.js | WebGLRenderer | 20 |
| three-app.js | Scene | 46 |
| three-app.js | Color | 47, 346, 1750 |
| three-app.js | FogExp2 | 48 |
| three-app.js | CanvasTexture | 68, 89, 113, 129, 430, 446, 601, 1153, 1774, 1801, 2021 |
| three-app.js | PMREMGenerator | 70 |
| three-app.js | MeshBasicMaterial | 92, 133, 608, 611, 626, 636, 1394, 1395, 1409, 1419, 1690, 1809, 1827, 1902 |
| three-app.js | Mesh | 96, 137, 359, 371, 378, 632, 879, 964, 1205, 1281, 1418, 1532, 1689, 1777, 1810, 1826, 1900 |
| three-app.js | PlaneGeometry | 96, 137, 632, 861, 1532, 1777 |
| three-app.js | PerspectiveCamera | 143 |
| three-app.js | Vector3 | 145, 317, 1176, 1635, 1652, 1951, 2051, 2102, 2487, 2488, 2515, 2518, 2572, 2844, 2845 |
| three-app.js | EffectComposer | 177 |
| three-app.js | RenderPass | 180 |
| three-app.js | SSAOPass | 182 |
| three-app.js | UnrealBloomPass | 190 |
| three-app.js | Vector2 | 191, 2482 |
| three-app.js | ShaderPass | 195, 198 |
| three-app.js | HemisphereLight | 203 |
| three-app.js | AmbientLight | 204 |
| three-app.js | DirectionalLight | 205, 230 |
| three-app.js | SpotLight | 218, 234 |
| three-app.js | Raycaster | 268, 2485, 2846 |
| three-app.js | mat | 344, 606, 620, 621, 840, 899, 917, 923, 929, 962, 1054, 1066, 1082, 1083, 1084, 1088, 1105, 1110, 1172, 1231, 1233, 1237, 1239, 1241, 1247, 1250, 1261, 1265, 1268, 1269, 1272, 1275, 1276, 1278, 1281, 1285, 1286, 1289, 1292, 1305, 1306, 1307, 1313, 1318, 1321, 1323, 1326, 1327, 1329, 1330, 1337, 1343, 1349, 1357, 1360, 1364, 1366, 1374, 1376, 1382, 1383, 1384, 1386, 1389, 1390, 1391, 1392, 1401, 1402, 1404, 1406, 1407, 1417, 1423, 1446, 1448, 1449, 1451, 1454, 1456, 1459, 1460, 1464, 1469, 1479, 1480, 1481, 1488, 1490, 1495, 1499, 1511, 1516, 1550, 1551, 1553, 1682, 1684, 1686, 1692, 1694, 1710, 1711, 1717, 1825, 1830, 1838, 1845, 1864, 1877, 1880, 1884, 1886, 1891, 1894 |
| three-app.js | MeshStandardMaterial | 345, 628, 851, 949, 950, 960, 1006, 1042, 1085, 1118, 1351, 1368, 1440, 1476, 1778 |
| three-app.js | box | 358, 606, 607, 610, 620, 621, 635, 840, 909, 917, 923, 929, 954, 957, 958, 1007, 1041, 1055, 1056, 1062, 1064, 1065, 1073, 1094, 1102, 1103, 1104, 1105, 1107, 1108, 1109, 1110, 1123, 1124, 1128, 1130, 1133, 1135, 1246, 1270, 1272, 1285, 1305, 1306, 1307, 1313, 1322, 1332, 1337, 1342, 1349, 1350, 1356, 1359, 1364, 1365, 1376, 1382, 1383, 1384, 1385, 1389, 1390, 1391, 1392, 1394, 1395, 1403, 1406, 1410, 1449, 1464, 1469, 1481, 1482, 1486, 1490, 1517, 1553, 1715, 1719, 1825, 1849, 1855, 1862, 1863, 1867, 1886, 1890, 1893 |
| three-app.js | BoxGeometry | 359, 370, 1810 |
| three-app.js | rbox | 366, 1231, 1232, 1236, 1238, 1240, 1250, 1265, 1268, 1276, 1299, 1300, 1301, 1318, 1320, 1326, 1327, 1331, 1334, 1335, 1401, 1402, 1407, 1443, 1446, 1447, 1450, 1459, 1460, 1480, 1516, 1550, 1552, 1682, 1684, 1686, 1687, 1711, 1714, 1876, 1883, 1885, 1887 |
| three-app.js | RoundedBoxGeometry | 369 |
| three-app.js | cyl | 377, 967, 968, 1260, 1275, 1278, 1286, 1289, 1295, 1297, 1338, 1343, 1367, 1374, 1417, 1422, 1424, 1453, 1455, 1462, 1485, 1487, 1488, 1497, 1498, 1499, 1510, 1511, 1512, 1692, 1694, 1830, 1843, 1845, 1866, 1877, 1881 |
| three-app.js | CylinderGeometry | 378 |
| three-app.js | LineSegments | 386 |
| three-app.js | EdgesGeometry | 387 |
| three-app.js | LineBasicMaterial | 388 |
| three-app.js | makeFloorTexture | 413, 436 |
| three-app.js | surface | 439, 452, 475, 485, 502, 512, 519, 528, 941 |
| three-app.js | makeWoodTexture | 451, 473, 474 |
| three-app.js | makeWallTexture | 499, 900, 1006 |
| three-app.js | makeRugTexture | 527, 1441 |
| three-app.js | makeArtTexture | 577, 608, 1409 |
| three-app.js | Group | 605, 619, 905, 937, 1010, 1051, 1097, 1215, 1271, 1333, 1500, 1853, 3127, 3137 |
| three-app.js | addGalleryFrame | 618, 663, 3144 |
| three-app.js | TextureLoader | 624 |
| three-app.js | buildGallery | 642, 3151 |
| three-app.js | PointLight | 667, 882, 1396, 1408, 1434, 1695, 1831, 1906 |
| three-app.js | buildFloors | 837, 3118 |
| three-app.js | Float32BufferAttribute | 877, 1203 |
| three-app.js | finishFurniture | 907, 1011, 1053, 1099, 1529, 3137 |
| three-app.js | buildCeilings | 940, 3120 |
| three-app.js | TorusGeometry | 964 |
| three-app.js | buildWalls | 971, 3120 |
| three-app.js | buildWindows | 1032, 3123 |
| three-app.js | buildDoors | 1080, 3124 |
| three-app.js | SpriteMaterial | 1155, 1426, 1501, 1914, 2016 |
| three-app.js | Sprite | 1156, 1426, 1502, 1914, 2016 |
| three-app.js | buildRoomLabels | 1161, 3139 |
| three-app.js | Matrix3 | 1176 |
| three-app.js | BufferGeometry | 1201 |
| three-app.js | buildFurniture | 1212, 3132 |
| three-app.js | SphereGeometry | 1281, 1418, 1689, 1826 |
| three-app.js | GLTFLoader | 1614 |
| three-app.js | Box3 | 1634, 1651, 2571 |
| three-app.js | buildBedsideLamps | 1674, 3133 |
| three-app.js | buildDetails | 1702, 3134 |
| three-app.js | buildExterior | 1725 |
| three-app.js | makeBuildingTexture | 1785, 1803 |
| three-app.js | buildFineDetails | 1836, 3135 |
| three-app.js | RingGeometry | 1901 |
| three-app.js | Plane | 2487, 2844 |
| garden.js | Group | 3, 285 |
| garden.js | CylinderGeometry | 11 |
| garden.js | IcosahedronGeometry | 11, 382 |
| garden.js | BoxGeometry | 11 |
| garden.js | BufferGeometry | 12, 18, 208 |
| garden.js | Float32BufferAttribute | 13, 19, 21, 126, 209, 210 |
| garden.js | CanvasTexture | 42, 134, 377 |
| garden.js | MeshLambertMaterial | 43, 135, 212, 357 |
| garden.js | MeshDepthMaterial | 44 |
| garden.js | Object3D | 45 |
| garden.js | Color | 45, 122 |
| garden.js | Frustum | 68 |
| garden.js | Matrix4 | 68 |
| garden.js | batch | 84, 370 |
| garden.js | InstancedMesh | 95, 382, 384, 385 |
| garden.js | Box3 | 96 |
| garden.js | Sphere | 96 |
| garden.js | PlaneGeometry | 116 |
| garden.js | Mesh | 135, 287, 398 |
| garden.js | branch | 136, 154, 157, 159, 163, 166, 172, 328, 332 |
| garden.js | Vector3 | 138, 153, 156, 159, 162, 165, 171, 327, 328, 331 |
| garden.js | spray | 141, 167, 173, 192, 281, 283, 333, 334 |
| garden.js | tree | 151, 182, 185, 186, 187, 188, 190 |
| garden.js | bush | 191, 202, 203, 204 |
| garden.js | box | 267, 269, 280, 298, 305, 312, 313, 314 |
| garden.js | part | 286, 290, 291, 299, 306 |
| garden.js | MeshStandardMaterial | 287 |
| garden.js | PointLight | 300 |
| garden.js | SpriteMaterial | 377 |
| garden.js | Sprite | 379 |
| garden.js | MeshBasicMaterial | 382, 384, 385 |
| interior.js | mat | 4, 5, 104, 105, 112, 117, 135, 146, 149, 152, 162 |
| interior.js | PlaneGeometry | 19, 30 |
| interior.js | MeshStandardMaterial | 20, 31 |
| interior.js | Mesh | 23, 31, 40, 81, 108, 149, 152 |
| interior.js | cyl | 36, 79, 85, 105, 115, 129, 136, 145, 146, 158, 159 |
| interior.js | TorusGeometry | 40, 108 |
| interior.js | Group | 75, 83, 100, 102, 125, 157, 160 |
| interior.js | SphereGeometry | 81, 149, 152 |
| interior.js | SpotLight | 91 |
| interior.js | rbox | 101, 112, 119, 121, 124, 128, 132, 135, 138, 140, 163 |
| interior.js | box | 116, 118, 122, 131, 141, 165, 166 |
| craft.js | MeshStandardMaterial | 6, 245, 279, 326 |
| craft.js | BoxGeometry | 11 |
| craft.js | SphereGeometry | 11, 53 |
| craft.js | CylinderGeometry | 12 |
| craft.js | Object3D | 13 |
| craft.js | Vector3 | 13, 41 |
| craft.js | Matrix3 | 13 |
| craft.js | Color | 13 |
| craft.js | pack | 16, 30, 31, 32, 34, 38, 42, 96, 105 |
| craft.js | ring | 33, 129, 130, 144, 221, 360, 428, 451, 460 |
| craft.js | TorusGeometry | 34 |
| craft.js | lathe | 36, 45, 79, 220, 444 |
| craft.js | LatheGeometry | 37 |
| craft.js | Vector2 | 37 |
| craft.js | pipe | 40, 88, 126, 224, 303, 366, 456, 463, 465 |
| craft.js | CatmullRomCurve3 | 41 |
| craft.js | TubeGeometry | 42 |
| craft.js | mat | 61, 67, 74, 90, 110, 258, 378, 424 |
| craft.js | Mesh | 62, 245, 279, 326, 472 |
| craft.js | rbox | 67, 75, 91, 111, 258, 378, 424 |
| craft.js | BufferGeometry | 241, 469 |
| craft.js | Float32BufferAttribute | 242, 243, 278, 325, 470 |
| craft.js | PlaneGeometry | 264, 312 |
| plumbing.js | mat | 4, 114, 119 |
| plumbing.js | LatheGeometry | 6 |
| plumbing.js | Vector2 | 6, 18 |
| plumbing.js | Mesh | 7, 12, 62 |
| plumbing.js | TubeGeometry | 12 |
| plumbing.js | CatmullRomCurve3 | 12 |
| plumbing.js | Vector3 | 12 |
| plumbing.js | cyl | 15, 64, 98, 116, 121, 124 |
| plumbing.js | ShaderMaterial | 19 |
| plumbing.js | RingGeometry | 62 |
| plumbing.js | MeshPhysicalMaterial | 64 |
| plumbing.js | InstancedMesh | 68 |
| plumbing.js | SphereGeometry | 68 |
| plumbing.js | MeshBasicMaterial | 68 |
| plumbing.js | Object3D | 69 |
| plumbing.js | rbox | 96, 97, 114, 115, 124 |
