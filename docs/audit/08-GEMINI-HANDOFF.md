# 潮汐 2.8.3 · Gemini 交接（2026-12-13）

## 接手目标

先完整阅读工作区根 DESIGN_SPEC.md、docs/audit/README.md、07-ticket1.md，再读本文件。07 是返工前快照，最新进展以本文和工作树为准。Ticket 0 已完成。用户已授权返工和验收 Ticket 1，尚未签收。仅继续 Ticket 1，暂不重做独立衣柜、灯塔湾、回忆/系统、家园。保留角色原画、拱形框、聊天暗度和可读气泡，无新增动作，不并发运行多个 Live2D。不要重置工作树或把本地缓存、密钥、聊天内容上传。

工作区 C:/Users/admin/Documents/ChatGPT/大肥鱼，Git 根在其下的潮汐。分支 local/chaoxi-2.8.3，HEAD 6582d8e9829a2d38c8197ffee1417ab165aafb53。Ticket 1 及返工都在未提交工作树，单独克隆 Git 获取不到。特别保留未跟踪 web/tide-ui.js、web/tide-ui.css、web/tide-previews.json 和 docs/audit。原规范位于仓库外。没有发布新版、更新 APK、重启用户客户端、部署服务或推送 GitHub。

## 当前实现

- 原生 JS 和 CSS，Windows WinForms/WebView2，Android Java WebView，Python/AstrBot。家园为 Three.js r128，未找到 Unity 项目。技术和资产详见 01–06。
- 顶栏、首页、聊天、非遮挡动作/换装抽屉、诊断和舞台见 web/index.html、app.js、companion.js、tide-ui.js、tide-ui.css、live2d-stage.html、stage-assets/avatar.mjs。服务端计划字段在 server/brain/server.py。Windows 测试见 desktop/Program.cs、build.ps1、smoke.js。
- 本次返工将首页睡眠与计划分离，首页共用 outfitData，调整常用次数、未确认写入提示、模型部件偏好。动作回执增加编号与 9 秒超时，补待机截图、预览回退、减弱动效和切换生理页时的舞台暂停。检查停止、重入抽屉、快速切页及舞蹈迟到回执。应用层和宿主的 FPS 口径见 05。
- 通过单一真实舞台顺序生成 52 张不同 WebP 缩略图，已保存为 web/tide-previews.json，覆盖 29 个非舞蹈动作、18 个角色表情和 5 个舞蹈入口。无新增动作。新增资源导致 csc 参数过长，构建脚本已切换临时响应文件。
- 仅有一个大肥鱼.moc3。50 个日常穿搭记录与规范列出的五套造型不能等同。当前只支持真实 Clothes3 领口、Clothes5 尾巴。禁止编造模型 ID，待用户补充模型预设或有证据的参数映射。历史存在 318 个物品条目，详见 03。

## 验收结果和下一步

1. 首轮隔离 Windows 全量测试已结束，48/49。报告 %TEMP%/chaoxi-smoke/ticket1-retest/report.json。唯一失败为 QQ 表情包测试沿用旧 title“表情”。源码已将测试选择器更新为 aria-label“聊天表情包”，并新增“休息状态与舞台回执恢复”测试，二者尚未重新编译执行。不要把旧报告当最终通过。52 张预览加载、尾巴真实参数开关恢复、开发者 FPS、首页和窄屏抽屉等原测试已通过。截图在同一测试目录，未对外发送。
2. 另用临时 SQLite 和源码中的 api_wardrobe_wear、daily_state 逐套写入并重读 50 套，检查同日覆盖及无效 ID 拒绝，均通过。未验证线上端到端写入或 50 套改变立绘。测试版禁止转发非 GET/HEAD，UI 写入测试使用模拟响应。最新 smoke.js 和 tide-ui.js 已通过 node --check。Git 检查按 Windows 行尾使用 git -c core.whitespace=cr-at-eol diff --check。
3. 请先从潮汐目录使用 PowerShell 7 重跑以下命令。使用新目录，避免旧 WebView 缓存。不要只跑 -QuickUI，它跳过 QQ 表情包。测试结束核对 complete 与每项 pass，若失败按原因修复再跑。

~~~powershell
./desktop/build.ps1 -Smoke
if ($LASTEXITCODE) { throw "构建失败" }
$dir = Join-Path $env:TEMP ("chaoxi-smoke/ticket1-" + (Get-Date -Format yyyyMMdd-HHmmss))
New-Item -ItemType Directory -Path $dir | Out-Null
$exe = Join-Path $env:TEMP 'chaoxi-smoke/潮汐-2.8.3.exe'
Start-Process -FilePath $exe -WindowStyle Hidden -ArgumentList @('--smoke', "$dir/report.json") -Wait
$r = Get-Content "$dir/report.json" -Raw | ConvertFrom-Json
$r.complete
$r.checks.Count
$r.checks | Where-Object { -not $_.pass } | Select-Object name,details
~~~

4. 继续核验三主题组件七态、失焦/取消、软键盘、横屏、高 DPI、加载失败、跨页面活动 ticker 和真实模型参数。确认预览内容与实际动作匹配。历史 FPS 9999 仅定位到可疑采样算法，原显示链尚未闭合。当前 GPU 为渲染器名称。Android 真机、完整性能压测和线上联调未做。验收后汇报改动、实际检查及缺失资源，等用户确认后再进下一单。
