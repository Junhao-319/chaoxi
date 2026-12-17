# 01 · 工程、存储与性能基线

审计日期 2026-12-13。上层目录为规范所在工作区，潮汐为独立 Git 根。本文路径相对潮汐。检查本地文件、历史提交、现有缓存目录结构与历史测试报告，未连生产环境。

## 运行链

| 层 | 代码 | 机制 |
|---|---|---|
| Windows | desktop/Program.cs 58–65、141–161、555、681、774 起，desktop/build.ps1 | C# WinForms、WebView2、回环服务 127.0.0.1:8862、静态资源与 API 转发、托盘和 WebMessage |
| Android | android/app/src/main/java/com/yg/cabinet/MainActivity.java 32、119–189、221 与 LocalServer.java 40、298–307 | Java WebView 加本机 HTTP 服务，tide 协议桥接通知和权限 |
| UI | web/index.html 20–28、64–73，web/app.js 1–48、151、4362 | 原生 DOM、经典脚本加 ES modules，hash 路由，无 React/Vue store。多层 CSS，tide-ui.css 最后加载 |
| 状态 | web/app.js 12、905、1338、2150、4085、4362，web/companion.js | 模块变量、cache、reads 请求复用、共享生理状态、消息轮询、DOM 与本地持久化并存。切换路由时清理旧监听与定时器 |
| 角色 | web/index.html 40–49、web/live2d-stage.html 112–151、192–262、web/stage-assets/avatar.mjs 58、398、852 | 同源 iframe，PIXI 与 Cubism 模型，postMessage 命令、目录和回执。闲置调帧、切页停 ticker。studio.html 为另一文档，详见 05 |
| 家园 | web/app.js 1454、web/house/official/static/three.html、three-app.js 143–248、3092、3155 | Three.js r128 WebGL，透视相机、阴影、材质、程序几何，条件式 EffectComposer、SSAO、Bloom 等，2D 可回退。库已引入不等于每帧开启 |
| 服务 | server/brain/server.py 50–61、559、1838，server/brain/chat_bridge.py、server/astrbot_plugin_xyw_panel、server/continuity.py、daily_wardrobe.py（server 下） | Python HTTP API、AstrBot 插件数据、日程和记忆。web/voice.js、pcm.js 与 voice/ 为语音相关路径。工作树版本不能证明线上已部署 |
| 交付 | desktop/smoke.js、desktop/test-room.cjs、preview/、release/ | 检查脚本、历史截图、打包产物分别管理。未启动构建或覆盖已安装程序 |

工作区没有可读 Unity 工程，Unity 版本及内置管线、URP、HDRP 均无从判定。[家园台账](04-house.md)按实际 WebGL 实现建档。

## 数据边界

- Windows 优先 E:\Chaoxi\Cache，另一路为 %LOCALAPPDATA%\Chaoxi\Cache。data 下按路径编码保存响应，WebView2 的 UserData 保存站点数据。窗口位置见 %APPDATA%\Chaoxi\win.txt（Program.cs 604）。测试使用隔离目录。密钥、真实消息、穿搭历史未收入报告。
- Android 为应用私有 getCacheDir()/fishbook 和 WebView 站点存储，缓存可被系统回收。两个设备按各自源隔离，浏览器收藏不自动跨端。
- web/app.js 1875–1991、2659、2902、3325、3820 起的 fb:* 涵盖语音、反应、置顶收藏、草稿、表情最近、字号及游标。web/presence.js 4–7 的 coast:* 控制通知及活动陪伴。web/tide-ui.js 开头及 93–156 使用本地最近、收藏和预览。web/bay.mjs 125、187 存贝壳、愿望。web/companion.js 400 使用 IndexedDB tide-photos。web/sw.js 只注销旧服务，不提供离线缓存。
- 服务端声明位置为 /opt/astrbot/data/plugin_data/fishgirl_brain/brain.sqlite3、同目录 stickers/files、share、draw，面板在上一级 astrbot_plugin_xyw_panel/state.json。套装目录在 /opt/astrbot/data/plugins/astrbot_plugin_fishgirl_brain/wardrobe_catalog.json，物品默认 /opt/fishbook/wardrobe_items.json，可由环境变量覆盖。未读线上内容。

## 历史性能样本

%TEMP%/chaoxi-smoke/ticket1-c/report.json 的 render 字段。three-app.js 3092–3101 每视角最多记前 100 个取整后的帧间隔。为了展示稳定段，另列前三个原值，其余 97 个按升序最近秩统计。调用数及三角形为最近一次 calls > 3 的记录，无法代表整帧全部后处理或峰值。

| 键 | 首三间隔 ms | P50 / P95 / P99 ms | 累计帧 | calls | 三角形 |
|---|---|---|---|---|---|
| overview | 1891 / 15083 / 38 | 29 / 46 / 154 | 2045 | 823 | 853198 |
| detail | 29 / 29 / 12 | 17 / 38 / 38 | 758 | 197 | 461024 |
| inside | 33 / 146 / 25 | 8 / 21 / 54 | 152 | 185 | 404280 |
| garden | 8 / 17 / 13 | 8 / 13 / 13 | 1799 | 493 | 737306 |

俯瞰样本中位间隔已超过 60 FPS 的 16.67 ms 预算。长间隔也可能跨切页或挂起，缺少时间线，不能归因于着色器。没有本轮 1080p、显卡/显存、CPU、常驻内存、冷启动或连续运行实测。后续应锁定规范 §9 的目标设备与分辨率，分开冷启动、预热后各固定镜位、切页和前后台，保留原始间隔及硬件信息再判断达标。

补充存储点见 web/app.js 58、68 的 fb: 路径缓存和 1882 的最近 200 条消息快照，web/stage-assets/app.mjs 697 的 xyw-board，以及 presence.mjs 6–26 的 tide:afterglow。
