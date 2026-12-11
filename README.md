# 潮汐

Windows 与 Android 的私人 AI 伴侣客户端。当前版本为 2.5.14。房间页面使用 Lysmor 0.9.4 官方发布包内的房间资源，许可和源码入口位于 `web/house/`。

## 构建

- Windows：PowerShell 7 下运行 `./desktop/build.ps1`。联机时，在启动客户端的进程环境里设置 `CHAOXI_SERVER_URL` 为你的后端基础地址。
- Android：准备 Android SDK 34、JDK 和本地签名库，运行 `./android/build.ps1 -ServerBaseUrl <你的后端基础地址>`。后端地址会写入此构建的 APK。也可以用本机环境变量 `CHAOXI_SERVER_URL` 提供地址。
- 无后端配置时，本地页面仍可打开。聊天和在线状态需要自己的后端服务。

## 2.5.14 更新

- 亲密页的滑块、状态卡、剖视图与事件记录共用即时状态。
- 安抚会同步更新紧张、欲望与热度，聊天、概览、生命和控制台展示同一份读数。

## 2.5.13 更新

- 亲密页、子宫剖视和状态读数同步。滑块即时预览，松手提交最终值，切页时继续完成保存。
- 聊天会影响共享的生理和情绪状态，生命历史采样采用同一套读数。
- 自选搭配与当前穿着同步，生命和控制台支持完整体征及趋势。

## 服务端组件

- 更新已有 AstrBot 生理插件时，使用 `server/astrbot_plugin_xyw_panel/` 中的入口和工作进程，并把 `web/stage-assets/` 下的 `engine.mjs`、`physiology.mjs`、`conversation.mjs`、`lactation.mjs` 放入插件的 `web/` 目录。
- `server/life_panel.py` 是 Fishbook 生命采样组件，使用 `HOUSE_PANEL` 配置共享生理状态接口。

## 2.5.8 更新

- 看海支持点按、拖动涟漪和微风模式，海浪声默认关闭。
- 校正 Lysmor 房间的门洞和第一人称位置，补齐漏画的家具。

## 许可证

本项目以 [GNU AGPL-3.0](LICENSE) 发布。房间页面来自 [Lysmor](https://github.com/Lingximo/Lysmor) v0.9.4，同样按 AGPL-3.0 提供，说明见 `web/house/`。
