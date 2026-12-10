# 潮汐

Windows 与 Android 的私人 AI 伴侣客户端。当前版本为 2.5.8。房间页面使用 Lysmor 0.9.4 官方发布包内的房间资源，许可和源码入口位于 `web/house/`。

## 构建

- Windows：PowerShell 7 下运行 `./desktop/build.ps1`。联机时，在启动客户端的进程环境里设置 `CHAOXI_SERVER_URL` 为你的后端基础地址。
- Android：准备 Android SDK 34、JDK 和本地签名库，运行 `./android/build.ps1 -ServerBaseUrl <你的后端基础地址>`。后端地址会写入此构建的 APK。也可以用本机环境变量 `CHAOXI_SERVER_URL` 提供地址。
- 无后端配置时，本地页面仍可打开。聊天和在线状态需要自己的后端服务。

## 2.5.8 更新

- 看海支持点按、拖动涟漪和微风模式，海浪声默认关闭。
- 校正 Lysmor 房间的门洞和第一人称位置，补齐漏画的家具。

## 许可证

本项目以 [GNU AGPL-3.0](LICENSE) 发布。房间页面来自 [Lysmor](https://github.com/Lingximo/Lysmor) v0.9.4，同样按 AGPL-3.0 提供，说明见 `web/house/`。
