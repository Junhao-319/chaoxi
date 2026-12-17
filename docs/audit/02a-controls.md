# 02A · 控件及隐藏行为索引

按源码位置查找。静态标签逐项列出，动态创建及绑定按源行合并，使用中文短标签或标识符。循环生成的菜单按定义点列出，数据驱动的每条消息、照片和衣物不按实例重复。命中不保证入口可达，也包含兼容分支。主路由、入口语义与可达性见 02。

## web/app.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 51 |  | 已连上她的服务器、离线 · 显示上次的数据、连接中… |
| 58 | localStorage.setItem('fb:' |  |
| 68 | localStorage.getItem('fb:' |  |
| 133 | el('button' | 搜索 |
| 134 |  | 搜索 |
| 135 |  | 搜索 |
| 136 | sb.onclick |  |
| 143 | el('button' |  |
| 144 | b.onclick |  |
| 145 |  | 资料 |
| 164 | el('button' |  |
| 172 | tab.onclick |  |
| 185 | toggle('selected' |  |
| 189 | toggle('on' |  |
| 205 |  | 刷新 |
| 246 | el('span' | 好感 Lv. |
| 247 | el('span' | 今天  |
| 248 | el('span' |  篇日记 |
| 249 | el('span' |  条记忆 |
| 269 |  | 还没写 |
| 279 |  | 今天这一身 ·  |
| 311 | el('button' | 取消 |
| 312 | el('button' | 保存 |
| 325 | cancel.onclick |  |
| 326 | mask.onclick |  |
| 327 | document.addEventListener('keydown |  |
| 328 | e.key === 'Escape' |  |
| 331 | ok.onclick |  |
| 367 | createElement('input' |  |
| 371 | inp.onkeydown |  |
| 372 | e.key === 'Enter' |  |
| 380 | el('div' | 在她写过、记住、说过的所有东西里找。 |
| 396 | el('div' | 共 、 条 |
| 472 |  | 写一篇 |
| 475 |  | 替她写一篇 |
| 540 |  | 记一条 |
| 543 |  | 让她记住一件事 |
| 576 | createElement('input' |  |
| 631 | inp.oninput |  |
| 692 | im.onclick |  |
| 707 | el('button' |  |
| 709 | moreBtn.onclick |  |
| 727 | el('button' |  |
| 730 | b.onclick |  |
| 742 | el('dialog' |  |
| 743 |  | 图片浏览 |
| 747 | el('button' |  |
| 748 |  | 关闭图片 |
| 750 | el('a' | 保存 |
| 752 | saveA.onclick |  |
| 755 | el('button' |  |
| 756 | el('button' |  |
| 757 |  | 上一张 |
| 758 |  | 下一张 |
| 759 | el('button' | 查看原消息 |
| 760 | el('button' | 图片加载失败 · 点击重试 |
| 762 | error.onclick |  |
| 766 | lb.addEventListener('close |  |
| 767 | x.onclick |  |
| 768 | lb.onclick |  |
| 793 | jump.onclick |  |
| 801 | prev.onclick |  |
| 802 | next.onclick |  |
| 803 | lb.onkeydown |  |
| 804 | event.key === 'ArrowLeft' · event.key === 'ArrowRight' |  |
| 806 | event.key === 'ArrowLeft' |  |
| 814 | lb.addEventListener('wheel |  |
| 820 | im.addEventListener('touchstart |  |
| 834 | im.addEventListener('touchmove |  |
| 849 | im.addEventListener('touchend |  |
| 856 | im.addEventListener('touchcancel |  |
| 857 | im.addEventListener('mousedown |  |
| 862 | lb.addEventListener('mousemove |  |
| 868 | lb.addEventListener('mouseup |  |
| 872 | lb.showModal |  |
| 926 |  | 外套、连衣裙、上衣、下装、袜子、鞋履、配饰、内搭、贴身 |
| 1025 | el('div' | 自选搭配 |
| 1028 | createElement('input' |  |
| 1031 | el('span' | 什么都不穿 |
| 1038 | el('button' |  |
| 1046 | el('div' | 最近穿过 |
| 1049 | el('button' |  |
| 1052 | b.onclick |  |
| 1116 | el('button' |  |
| 1118 | x2.onclick |  |
| 1132 | el('button' | 整套 |
| 1133 | all.onclick |  |
| 1138 | el('button' |  |
| 1141 | b.onclick |  |
| 1161 | el('button' | 正在穿、换上这套 |
| 1163 | wear.onclick |  |
| 1181 | toggle('lb-lingerie' |  |
| 1182 | toggle('lb-him' |  |
| 1185 | none.onclick |  |
| 1214 | c.onclick |  |
| 1254 | createElement('input' |  |
| 1258 | el('button' |  |
| 1259 |  | 开 |
| 1292 | ok.onclick |  |
| 1293 | inp.onkeydown · e.key === 'Enter' |  |
| 1296 | nudeCk.onchange |  |
| 1304 | save.onclick |  |
| 1382 | window.addEventListener('chaoxi-physio-change |  |
| 1399 |  | 睡着了 |
| 1412 | el('div' | 正在读取状态… |
| 1418 |  | 刷新 |
| 1423 | el('div' | 状态暂时无法显示，请刷新重试。 |
| 1436 |  | 生理面板 |
| 1441 | window.addEventListener('message |  |
| 1446 | localStorage.getItem('fb:draft' |  |
| 1447 | localStorage.setItem('fb:draft' |  |
| 1458 | el('button' | 回到聊天 |
| 1459 | backToChat.onclick |  |
| 1461 |  | 小鱼丸的家 |
| 1464 | el('button' |  |
| 1465 | el('button' |  |
| 1471 | view3d.onclick |  |
| 1472 | view2d.onclick |  |
| 1473 | el('a' | 来源 |
| 1485 | window.addEventListener('message |  |
| 1500 |  | 让她发一条 |
| 1534 | el('div' | 最后更新：、（QQ 那边断了就不会再刷新） |
| 1572 | el('button' | 回到聊天 |
| 1573 | returnButton.onclick |  |
| 1577 |  | 灯塔湾海景 |
| 1584 | el('p' | 点按或拖过水面，泛起涟漪 |
| 1587 | el('button' | 拨一下水 |
| 1590 | el('button' | 微风 |
| 1594 | el('button' | 暂停海浪 |
| 1598 | el('button' | 开启海浪声 |
| 1602 | el('label' | 音量 |
| 1603 | el('input' |  |
| 1609 | el('button' | 全屏 |
| 1669 | el('div' | 暂时没能读取星图数据。 |
| 1670 |  | 刷新 |
| 1687 |  | 按类型筛选 |
| 1689 | el('button' |  |
| 1690 | el('span' · el('b' |  |
| 1698 | el('p' | 拖动旋转 · 滚轮或双指缩放、暂无记忆 · 可以拖动探索星空 |
| 1701 |  | 刷新 |
| 1706 | button button 关闭详情 | 关闭详情 |
| 1710 | button button | 暂停星流 |
| 1711 | button button 缩小 | 缩小 |
| 1712 | button button · button button 放大 | 复位、放大 |
| 1716 | el('button' | 找星点 |
| 1722 | el('input' |  |
| 1725 |  | 搜索星点 |
| 1749 | el('button' |  |
| 1753 | result.onclick |  |
| 1760 | finderButton.onclick |  |
| 1768 | finder.onkeydown |  |
| 1769 | event.key === 'Escape' |  |
| 1774 | input.oninput |  |
| 1791 | localStorage.getItem('fb:tts' |  |
| 1849 | localStorage.setItem('fb:tts' |  |
| 1872 | localStorage.getItem('fb:tts' |  |
| 1875 | localStorage.setItem('fb:tts' |  |
| 1937 | confirm('删掉这条？' | 删掉这条？ |
| 1968 | localStorage.getItem('fb:reacts' |  |
| 1971 | localStorage.setItem('fb:reacts' |  |
| 1986 | localStorage.getItem('fb:bookmarks' |  |
| 1991 | localStorage.setItem('fb:bookmarks' |  |
| 2030 | el('button' |  |
| 2031 | el('strong' · el('span' | 置顶消息 |
| 2032 | jump.onclick |  |
| 2033 | el('button' |  |
| 2034 |  | 取消置顶 |
| 2035 | clear.onclick |  |
| 2069 | el('button' |  |
| 2072 |  | 移除  |
| 2073 | remove.onclick |  |
| 2082 | el('span' | 正在上传图片… |
| 2160 | el('button' | 跳舞 |
| 2163 | el('button' | 动作与表情 |
| 2166 | el('button' | 快捷换装 |
| 2168 | quick.onclick · open('换装' | 换装 |
| 2170 | el('button' | 重试加载 |
| 2182 | dance.onclick |  |
| 2186 | manual.onclick |  |
| 2187 | retry.onclick |  |
| 2222 | window.addEventListener('message |  |
| 2310 |  | 已选 、 条 |
| 2312 | toggle('chat-selecting' |  |
| 2339 |  | 多选 |
| 2344 |  | 喜欢、赞、笑哭、惊讶、难过 |
| 2345 | el('button' |  |
| 2348 | reaction.onclick |  |
| 2354 | createElement('button' |  |
| 2356 | b.onclick |  |
| 2369 | document.addEventListener('click |  |
| 2370 | document.addEventListener('scroll |  |
| 2371 | document.addEventListener('keydown · event.key === 'Escape' |  |
| 2379 | el('input' |  |
| 2383 |  | 选择 、 的消息 |
| 2384 | select.onchange |  |
| 2388 | el('div' | 我 |
| 2391 |  | 小鱼丸 |
| 2405 | im.onclick |  |
| 2406 | im.oncontextmenu |  |
| 2409 | node.addEventListener('touchstart |  |
| 2412 | node.addEventListener('touchend |  |
| 2413 | node.addEventListener('touchmove |  |
| 2432 | b.oncontextmenu |  |
| 2435 | node.addEventListener('touchstart |  |
| 2440 | node.addEventListener('touchend |  |
| 2441 | node.addEventListener('touchmove |  |
| 2446 | el('button' |  |
| 2450 |  | 听她念 |
| 2451 |  | 播放或停止这条语音 |
| 2452 | sp.onclick |  |
| 2461 | el('button' | 重发 |
| 2462 | r.onclick |  |
| 2472 | el('button' |  |
| 2473 |  | 回应消息 |
| 2474 | rb.onclick |  |
| 2480 | el('button' |  |
| 2481 | el('span' |  |
| 2482 |  | 消息选项 |
| 2483 |  |  消息选项 |
| 2484 | t.onclick |  |
| 2489 | av.onclick |  |
| 2490 | el('span' | 回复未收完整 |
| 2509 | el('button' | ↑ 加载更早、没有更早的消息 |
| 2512 | older.onclick |  |
| 2536 | el('div' | 以下是新消息 |
| 2580 | el('div' | 鱼 |
| 2659 | localStorage.removeItem('fb:draft' |  |
| 2815 | window.addEventListener('online |  |
| 2859 | confirm('换一段新对话？这边的记录会清空，她也会从头开始聊。' | 换一段新对话？这边的记录会清空，她也会从头开始聊。 |
| 2883 | ta.oninput |  |
| 2891 | panel.showModal |  |
| 2920 | el('button' |  |
| 2931 | tile.onclick |  |
| 2959 |  | 表情包 |
| 2971 | el('button' | 加载失败，重试 |
| 2972 | retry.onclick |  |
| 2981 | el('div' | 正在加载表情包… |
| 2985 | el('h3' | 最近使用 |
| 2993 | button button | 表情包预览、发送表情 |
| 2999 | scroll.addEventListener('scroll |  |
| 3044 | el('dialog' |  |
| 3047 | el('header' |  |
| 3048 | el('h2' | 表情 |
| 3050 | el('button' |  |
| 3052 |  | 关闭表情面板 |
| 3053 | close.onclick |  |
| 3059 | el('button' | QQ 表情包 |
| 3060 | el('button' | 颜文字与表情 |
| 3067 | imageTab.onclick |  |
| 3068 | textTab.onclick |  |
| 3071 |  | 颜文字、表情 |
| 3075 | el('button' |  |
| 3076 | button.onclick |  |
| 3222 |  | 最近聊天 ·  |
| 3270 |  | ) 小鱼丸、潮汐 · 小鱼丸 |
| 3301 |  | 正在加载… |
| 3320 |  | 重试加载 |
| 3327 | localStorage.getItem('fb:font' |  |
| 3349 | localStorage.setItem('fb:font' |  |
| 3375 | el('span' | 引用我、引用她 |
| 3377 | el('button' |  |
| 3378 | x.onclick |  |
| 3460 | localStorage.getItem('tide:breeze' |  |
| 3481 | localStorage.setItem('tide:breeze' |  |
| 3533 | el('button' | 语音回我 |
| 3536 | voice.onclick |  |
| 3544 | el('button' |  |
| 3545 |  | 填入输入框 |
| 3546 | b.onclick |  |
| 3551 | el('button' |  |
| 3553 |  | 快捷短语 |
| 3562 | toggle.onclick |  |
| 3563 | bar.addEventListener('click |  |
| 3564 | bar.onkeydown · e.key==='Escape' |  |
| 3567 |  | 语音回我 |
| 3581 | el('dialog' |  |
| 3582 |  | 聊天资料 |
| 3584 | el('button' | 关闭 |
| 3585 | close.onclick |  |
| 3586 | el('h2' | 聊天资料 |
| 3589 | el('button' | 加载更早 |
| 3603 | el('button' |  |
| 3604 | label.onclick |  |
| 3607 | el('a' | 打开链接 |
| 3630 | el('button' |  |
| 3638 | tile.onclick |  |
| 3669 | toggle('chat-library-grid' |  |
| 3678 |  | 收藏、图片、链接 |
| 3679 | el('button' |  |
| 3681 | tab.onclick |  |
| 3685 | more.onclick |  |
| 3686 | dialog.addEventListener('close |  |
| 3689 | dialog.showModal |  |
| 3690 | select('favorites' |  |
| 3729 | el('button' | 回聊天 |
| 3730 | returnButton.onclick |  |
| 3734 | createElement('input' |  |
| 3738 | el('button' | 搜索 |
| 3749 | el('div' | 没有找到匹配的消息、正在搜索… |
| 3771 | row.onclick |  |
| 3830 | localStorage.setItem('fb:lastid' |  |
| 3846 | localStorage.getItem('fb:lastid' |  |
| 3889 | localStorage.setItem('fb:lastid' |  |
| 3929 | top.onkeydown · e.key==='Enter' · e.key===' ' |  |
| 3930 | top.onclick |  |
| 3958 |  | 查看穿搭和状态 |
| 3959 |  | 查看穿搭和状态 |
| 3986 | el('button' | 字号  |
| 3988 | fb.onclick |  |
| 3989 | el('button' | 导出记录 |
| 3990 | eb.onclick |  |
| 3991 | el('button' | 主动 … |
| 3993 | pb.onclick |  |
| 3994 | el('button' | 频繁 … |
| 3996 | qb.onclick |  |
| 3997 | el('button' | 音色  |
| 3999 | vb.onclick |  |
| 4000 | el('button' | 语速  |
| 4002 | rb.onclick |  |
| 4017 | el('button' · alerts.onclick | 提醒与陪伴 |
| 4019 | el('button' | 通知已开启、开启桌面通知 |
| 4022 | notifications.onclick |  |
| 4068 | el('button' | 资料 |
| 4070 |  | 聊天资料和收藏 |
| 4071 |  | 聊天资料和收藏 |
| 4072 | library.onclick |  |
| 4074 | el('button' |  |
| 4076 | mobileStage.onclick |  |
| 4077 | toggle('show-stage' |  |
| 4093 | box.addEventListener('click |  |
| 4101 | el('button' |  |
| 4103 |  | 回到最新消息 |
| 4104 | jump.onclick |  |
| 4112 | createElement('input' |  |
| 4118 | file.onchange |  |
| 4119 | el('button' |  |
| 4121 |  | 发图 |
| 4123 |  | 发图 |
| 4124 | attBtn.onclick |  |
| 4125 | el('button' |  |
| 4127 |  | 聊天表情包 |
| 4128 |  | 聊天表情包 |
| 4129 | emoBtn.onclick |  |
| 4134 |  | 消息输入 |
| 4143 | localStorage.getItem('fb:draft' |  |
| 4145 | ta.oninput |  |
| 4151 | localStorage.setItem('fb:draft' |  |
| 4153 | ta.onkeydown |  |
| 4155 | e.key === 'Process' |  |
| 4156 | e.key === 'Enter' |  |
| 4158 | ta.addEventListener('paste |  |
| 4159 | box.addEventListener('dragover |  |
| 4160 | box.addEventListener('drop |  |
| 4161 | el('button' | 发送 |
| 4163 | btn.onclick |  |
| 4178 | el('div' |  |
| 4181 | el('button' | 复制所选 |
| 4182 | copySelected.onclick |  |
| 4190 | el('button' | 退出多选 |
| 4191 | cancelSelect.onclick |  |
| 4192 | el('span' |  |
| 4264 | localStorage.removeItem('fb:lastid' |  |
| 4286 | localStorage.setItem('fb:lastid' |  |
| 4348 | el('div' | 她能做什么 |
| 4372 | toggle('home-mode' |  |
| 4376 | toggle('reading-mode' |  |
| 4379 | toggle('sea-mode' |  |
| 4386 | toggle('chat-mode' |  |
| 4416 | backBtn.onclick |  |
| 4420 | window.addEventListener('hashchange |  |
| 4421 | document.addEventListener('visibilitychange |  |
| 4437 | toggle('shore' |  |
| 4456 | window.addEventListener('hashchange |  |
| 4457 | window.addEventListener('resize |  |
| 4458 | document.addEventListener('visibilitychange |  |
| 4506 | document.addEventListener('keydown |  |
| 4529 | window.addEventListener('unhandledrejection |  |

## web/bay.mjs

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 42 | make('button' · b.onclick |  |
| 45 | button('一起玩' | 一起玩 |
| 56 | Tide.openDialog |  |
| 66 | play('沙滩画画' | 沙滩画画 |
| 67 | open('沙滩画画' | 沙滩画画、你先画。留块空地给我，我也想添两笔。 |
| 88 | c.onpointerdown |  |
| 89 | c.onpointermove |  |
| 93 | c.onpointerup · c.onpointercancel |  |
| 112 | d.addEventListener('close |  |
| 114 | button('重画' · button('换小鱼丸画' | 重画、换小鱼丸画 |
| 117 | play('捡贝壳' | 捡贝壳 |
| 118 | open('捡贝壳' | 捡贝壳、潮水退了。你挑一个，另一个我来挑。 |
| 125 | localStorage.getItem('tide:shells' |  |
| 136 | localStorage.setItem('tide:shells' | 这次没能保存收藏 |
| 147 | play('追浪花' | 追浪花 |
| 148 | open('追浪花' | 追浪花、浪花到脚边时按「跳」。我跟你一起！ |
| 150 | make('i' · make('span' | 你、小鱼丸 |
| 152 | button('开始' | 开始 |
| 181 | d.addEventListener('close |  |
| 184 | play('流星许愿' | 流星许愿 |
| 185 | open('一起许愿' | 一起许愿、愿望只有你能看到，保存在这台设备上。 |
| 186 | make('textarea' | 把愿望写在这里… |
| 187 | localStorage.getItem('tide:wish' |  |
| 188 | button('许好了' | 许好了 |
| 190 | localStorage.setItem('tide:wish' |  |
| 197 | play('海边合照' | 海边合照 |
| 198 | open('海边合照' | 海边合照、选一个动作。可以加一张你的照片，合照只在本机生成。 |
| 202 | make('div' |  |
| 213 |  | 姿势、当前、抬手、狗尾草、竖指、开心挥动、害羞、气鼓鼓、惊讶、不好意思、心动、调皮、温柔、委屈 |
| 214 |  | 光线、当前、晨光、晴昼、落日、月夜 |
| 215 |  | 快门、即拍、3 秒、5 秒 |
| 216 |  | 表情、当前、脸红、屑屑眼、爱心眼、圈圈眼、兔牙、流泪、流冷汗、黑脸、黑框眼镜、单片眼镜 |
| 217 | make('input' |  |
| 218 |  | 选择你的照片 |
| 219 | button('拍下这一刻' | 拍下这一刻 |
| 294 |  | 刚在灯塔湾拍了合照 |
| 308 | play('海边相册' | 海边相册 |
| 309 | play('海边回忆' | 海边回忆 |
| 310 | play('安静陪伴' | 安静陪伴 |
| 311 | play('光线与天气' | 光线与天气 |
| 312 | play('静静坐会儿' | 静静坐会儿 |

## web/companion.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 10 | localStorage.getItem('tide:' |  |
| 11 | localStorage.setItem('tide:' |  |
| 23 | make('dialog' |  |
| 24 | make('button' |  |
| 25 |  | 关闭 |
| 26 | close.onclick |  |
| 34 | d.onclick |  |
| 36 | d.showModal |  |
| 43 |  | 更多功能 |
| 67 | make('button' |  |
| 72 | b.onclick |  |
| 85 | group('角色生活' | 角色生活 |
| 86 | group('情感回忆' | 情感回忆、日常小事、海边相册、海边回忆 |
| 87 | group('系统服务' | 系统服务、天气与光线、提醒与陪伴 |
| 140 | nav.addEventListener('pointerleave |  |
| 141 | nav.addEventListener('focusout |  |
| 142 | nav.addEventListener('focusin |  |
| 143 | nav.addEventListener('pointermove |  |
| 150 | nav.addEventListener('pointerdown |  |
| 158 | nav.addEventListener('pointercancel |  |
| 159 | nav.addEventListener('click |  |
| 163 | nav.onkeydown |  |
| 164 | e.key==='Escape' |  |
| 168 | e.key==='ArrowDown' |  |
| 177 | e.key==='Home' · e.key==='End' |  |
| 184 | more.onclick |  |
| 191 | window.addEventListener('resize |  |
| 192 | document.addEventListener('pointerdown |  |
| 193 | document.addEventListener('keydown |  |
| 194 | e.key==='Escape' |  |
| 196 | nav.addEventListener('focusout |  |
| 201 | make('button' |  |
| 202 | icon.onclick |  |
| 203 |  | 天气与光线 |
| 205 |  | 晨光、晴昼、落日、月夜、雨、雪、多云、晴 |
| 230 |  |  · 天气与光线 |
| 252 | openDialog('天气与光线' | 天气与光线 |
| 260 |  | 日海岸 |
| 266 | d.addEventListener('close |  |
| 271 | make('button' | 跟随时间 |
| 277 | b.onclick |  |
| 286 | make('input' | 输入城市名 |
| 287 | make('p' | 选择城市后每小时更新。手动选择天气可关闭同步。 |
| 288 | make('a' | 天气数据来自 Open-Meteo |
| 290 | make('button' | 查找 |
| 291 | make('h3' | 同步城市天气 |
| 301 | make('button' |  |
| 302 | b.onclick | 正在同步… |
| 315 | document.addEventListener('visibilitychange |  |
| 343 | openDialog('日常小事' | 日常小事 |
| 345 | make('p' | 一起去花园走走吧。 |
| 347 | make('div' · make('button' | 移除 |
| 348 | forget.onclick |  |
| 386 | openDialog('我们的灯塔湾' | 我们的灯塔湾 |
| 388 | make('p' | 还没有海边回忆。 |
| 394 | make('time' · make('b' · make('span' | 看海 |
| 400 | open('tide-photos' |  |
| 415 | openDialog('海边相册' | 海边相册 |
| 416 | make('p' | 照片只保存在这台设备上，点照片可另存。 |
| 419 | d.addEventListener('close |  |

## web/feedback.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 2 | createElement('button' |  |
| 7 | localStorage.getItem('tide:sound' |  |
| 9 |  | 关闭界面音效、开启界面音效 |
| 50 | toggle.onclick |  |
| 52 | localStorage.setItem('tide:sound' |  |
| 59 | document.addEventListener('pointerdown |  |
| 60 | document.addEventListener('keydown |  |
| 61 | document.addEventListener('click |  |
| 70 | document.addEventListener('load |  |
| 75 | doc.addEventListener('pointerdown |  |
| 76 | doc.addEventListener('click |  |
| 83 | nav.addEventListener('wheel |  |
| 88 | document.addEventListener('visibilitychange |  |

## web/house/official/static/app.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 1313 |  | 户型加载失败，刷新试试 |
| 1317 | window.addEventListener('resize |  |
| 1319 | canvas.addEventListener('click |  |

## web/house/official/static/chaoxi-bridge.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 99 |  | 生活阳台 |
| 209 | window.addEventListener('message |  |

## web/house/official/static/garden.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 388 |  | 荡秋千 |
| 389 |  | 摇花树 |
| 390 |  | 庭院灯 |
| 391 |  | 浇花 |

## web/house/official/static/index.html

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 6 |  | 小鱼丸的家 |
| 14 | a three.html | 小鱼丸的家、3D 视角 → |
| 38 |  | 正在 |
| 52 |  | 你 |
| 58 | a three.html?garden | 去林间花园 → |
| 63 |  | 刚刚 |

## web/house/official/static/interior.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 6 | localStorage.getItem('tide:home:' |  |
| 7 | localStorage.setItem('tide:home:' |  |
| 15 | cloth.onclick |  |
| 197 |  | 洗衣、洗涤中、去晾衣、晾晒中、收衣叠好 |

## web/house/official/static/pet.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 47 | play('quick_nap' |  |
| 50 | play('target_point_run' |  |
| 58 | play('arrival_wave' |  |
| 64 | play('breathing' |  |
| 66 | document.addEventListener('visibilitychange |  |

## web/house/official/static/route.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 152 | a |  |

## web/house/official/static/three-app.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 175 | qs.get('nopost') |  |
| 181 | qs.get('ssao') |  |
| 248 | qs.get('quality') |  |
| 253 | qs.get('az') |  |
| 254 | qs.get('az') |  |
| 255 | qs.get('dist') |  |
| 256 | qs.get('hour') |  |
| 257 | qs.get('hour') |  |
| 258 | qs.get('shadow') |  |
| 259 | qs.get('expr') |  |
| 260 | qs.get('el') |  |
| 261 | qs.get('tx') |  |
| 262 | qs.get('tz') |  |
| 263 | qs.get('el') |  |
| 265 | qs.get('tx') |  |
| 266 | qs.get('tz') |  |
| 310 |  | 入口 |
| 311 |  | 西墙 |
| 312 |  | 东墙 |
| 313 |  | 北墙 |
| 704 | toggle('in-utility' |  |
| 726 | $('utility').onclick |  |
| 727 | $('away').onclick |  |
| 728 | $('wash').onclick |  |
| 729 | $('tend').onclick |  |
| 739 | toggle('in-garden' |  |
| 788 | $('wide').onclick |  |
| 789 | $('visit').onclick |  |
| 794 | createElement('button' |  |
| 796 | btn.onclick |  |
| 833 |  | 关庭院灯、开庭院灯 |
| 2028 | toggle('depth-actor' |  |
| 2184 |  | 拖动行走 · WASD 或方向键 |
| 2199 | pad.onpointerdown |  |
| 2205 | pad.onpointermove |  |
| 2206 | pad.onpointerup · pad.onpointercancel |  |
| 2208 | window.addEventListener('keydown |  |
| 2213 | window.addEventListener('keyup |  |
| 2214 | window.addEventListener('blur |  |
| 2215 | document.addEventListener('visibilitychange |  |
| 2232 |  | 第一人称 ·  |
| 2306 |  | 走进房间 · 画廊· |
| 2315 | toggle('show' |  |
| 2339 | toggle('on' |  |
| 2342 | toggle('on' |  |
| 2348 | el.onclick |  |
| 2380 | a # fp-exit2 | 拖动看四周 · 滚轮调视野 · 点房间切换 · 、F 返回俯瞰 |
| 2383 | ex.onclick |  |
| 2392 | a # fp-enter · a index.html | 拖拽平移 · 滚轮缩放 · 、走进房间、回到 2D 平面图 |
| 2439 | bar.addEventListener('click |  |
| 2449 | bar.addEventListener('click |  |
| 2474 | $('track').onclick |  |
| 2669 | toggle('on' |  |
| 2706 | toggle('notice' |  |
| 2722 |  | 我也要喝，给我留一口。、闻起来香香的。、杯子放这儿就好。 |
| 2741 |  | 一起吃点心、一人一半。哎，掰歪了……大的给你。、你先挑，草莓那个……算了算了，你挑嘛。 |
| 2754 | inviteButton.onclick |  |
| 2762 | inviteButton.onclick |  |
| 2816 | $('location-pin').onclick |  |
| 2822 | btn.addEventListener('click |  |
| 2829 | toggle('on' |  |
| 2849 | canvas.addEventListener('pointerdown |  |
| 2855 | canvas.addEventListener('pointermove |  |
| 2861 | canvas.addEventListener('pointerup |  |
| 2893 | tvBtn.addEventListener('click |  |
| 2929 | tvLook.addEventListener('click |  |
| 2932 | tvClose.addEventListener('click |  |
| 2957 |  | 高画质启用环境光遮蔽和柔光 |
| 2960 | qBtn.addEventListener('click |  |
| 3115 | qs.get('noshadow') |  |
| 3154 | qs.has('garden') |  |
| 3155 | qs.get('post') |  |
| 3163 | window.addEventListener('resize |  |
| 3164 | canvas.addEventListener('pointerdown |  |
| 3165 | canvas.addEventListener('pointermove |  |
| 3166 | canvas.addEventListener('pointerup |  |
| 3167 | canvas.addEventListener('pointercancel |  |
| 3169 | canvas.addEventListener('dblclick |  |
| 3178 | canvas.addEventListener('wheel |  |
| 3179 | canvas.addEventListener('touchmove |  |
| 3180 | canvas.addEventListener('touchend |  |
| 3186 | vb.onclick |  |
| 3187 | window.addEventListener('keydown |  |
| 3189 | e.key === 'f' · e.key === 'F' |  |
| 3192 | e.key === 'Escape' |  |
| 3202 | qs.get('fp') · qs.get('view') |  |
| 3203 | qs.get('room') |  |
| 3206 | qs.get('autox') |  |

## web/house/official/static/three.html

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 6 |  | 小鱼丸 · 大平层 3D |
| 110 |  | 小鱼丸、的家 |
| 125 | button viewbtn 快捷键 F：切换第一人称 / 俯瞰 | 快捷键 F：切换第一人称 / 俯瞰、走进房间 |
| 127 | a # fp-enter · a index.html | 拖拽平移 · 滚轮缩放 · 、走进房间、回到 2D 平面图 |
| 130 | button her | 她此刻 |
| 131 | button her_room | 她的房间 |
| 132 | button living | 客厅 |
| 133 | button laundry | 生活阳台 |
| 134 | button kitchen | 厨房 |
| 135 | button toilet | 厕所 |
| 136 | button gallery | 画廊 |
| 137 | button balcony | 阳台 |
| 138 | button dad_room | 我的房间 |
| 139 | button hall | 玄关 |
| 140 | button exit | 俯瞰 |
| 144 | button gallery-entry | 入口 |
| 145 | button gallery-west | 西墙 |
| 146 | button gallery-east | 东墙 |
| 147 | button gallery-north | 北墙 |
| 151 | button button 和小鱼丸打招呼 location-pin | 和小鱼丸打招呼 |
| 152 | button curtains 开合全屋布帘 | 开合全屋布帘、合窗帘 |
| 153 | button wash · button tend · button away | 洗衣、浇花、全屋 |
| 155 | button invite button |  |
| 157 | button visit | 花园 |
| 158 | button utility | 洗衣 |
| 159 | button wide | 看全景 |
| 160 | button track | 跟随 |
| 161 | button pet | 摸头 |
| 162 | button feed | 吃点东西 |
| 163 | button water | 倒水 |
| 164 | button play | 猜拳 |
| 165 | button wake | 叫醒 |
| 166 | button lamp | 灯光 |
| 167 | button tvbtn | 电视 |
| 168 | button qbtn | 画质：中 |
| 173 | button tvlook · button tvclose | 把屏幕投到房间电视、让她看一眼、关掉 |

## web/house/source.html

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 5 |  | 小鱼丸的家 · 源码 |
| 12 | a whale/THIRD_PARTY_ASSETS.md · a whale/ASSET-LICENSE.md · a official/static/pet.js · a official/static/route.js · a official/static/home.css | 动画来源及授权、素材许可摘要、房间动作、寻路、样式 |
| 13 | a https://github.com/Lingximo/Lysmor/releases/tag/v0.9.4 · a official/README.md | 官方发布、上游房间说明 |
| 14 | a official/static/three.html · a official/static/three-app.js · a official/static/index.html · a official/static/app.js | 3D 页面源码、3D 渲染源码、2D 页面源码、2D 渲染源码 |
| 15 | a official/static/plumbing.js · a official/static/craft.js · a official/static/interior.js · a official/static/garden.js | 卫浴与水流、家具细节、室内与生活阳台、花园 |
| 16 | a official/static/chaoxi-bridge.js · a official/plan.json | 潮汐适配脚本、发布包户型 |
| 17 | a LICENSE.txt | AGPL-3.0 许可证全文 |

## web/index.html

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 11 |  | 潮汐 |
| 13 |  | 潮汐 |
| 34 | a #/home 潮汐首页 | 潮汐首页、潮汐 |
| 35 |  | 潮汐功能 |
| 39 |  | 大肥鱼 Live2D 舞台 |
| 41 | iframe stageFrame 大肥鱼 Live2D | 大肥鱼 Live2D |
| 53 | button back 返回 | 返回 |

## web/live2d-stage.html

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 7 |  | 大肥鱼 · Live2D |
| 95 |  | 大肥鱼 |
| 143 | stage.addEventListener('pointerdown |  |
| 144 | stage.addEventListener('pointermove |  |
| 191 | window.addEventListener('message |  |
| 225 |  | 这支舞没有播放成功 |
| 238 |  | 舞蹈正在加载，请稍后再试 |
| 258 |  | 待机 |
| 260 |  | 动作没有播放成功： |
| 262 |  | 动作加载失败 |

## web/monitoring.mjs

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 39 | el('button' |  |
| 41 | node.addEventListener('click |  |
| 82 | window.addEventListener('chaoxi-physio-change |  |
| 83 | root.addEventListener('monitor-close |  |
| 89 | el('a' | 打开亲密面板 |
| 96 | el('p' | 状态暂不可用 |
| 115 | el('label' | 指标 |
| 116 | el('select' |  |
| 120 |  | 时间范围 |
| 122 | el('span' | 阴影为睡眠时段 |
| 126 | el('div' | 正在加载采样… |
| 131 | el('input' |  |
| 133 | el('span' | 查看采样 |
| 225 | slider.addEventListener('input |  |
| 226 | select.addEventListener('change |  |
| 227 | canvas.addEventListener('pointerdown |  |
| 228 | canvas.addEventListener('pointermove |  |
| 252 | root.addEventListener('monitor-close |  |
| 270 | el('h2' | 当前生命状态 |
| 271 | el('p' | 与生理面板同步 · 、上次生命采样 · 、当前状态暂不可用 |
| 273 | el('p' | 最近聊天 ·  |
| 307 | el('span' | 累计采样 、 条、累计采样暂不可用 |
| 308 | el('span' | 覆盖 、 天 |
| 315 | el('p' | 最近聊天 ·  |
| 347 | el('p' | 暂无动态 |
| 348 |  | 记忆、情绪、活动 |
| 351 | el('time' · el('span' | 动态 |
| 360 | el('p' | 正在读取备份目录… |
| 362 | button('创建备份' | 创建备份 |
| 381 | el('p' | 还没有备份 |
| 388 | button('校验' | 校验 |
| 400 | el('a' | 下载 |
| 406 | el('p' | 备份目录暂不可用 |
| 423 | el('h2' | 运行状态 |
| 424 | el('p' | 最近检测 · 、最近检测时间未返回 |
| 432 | el('p' | 服务检查暂不可用 |
| 436 | el('b' | 服务 |
| 449 |  | 最近聊天 |
| 479 |  | 最近聊天 |

## web/motion.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 54 | document.addEventListener('pointermove |  |
| 72 | window.addEventListener('blur |  |
| 73 | document.addEventListener('pointerleave |  |
| 74 | document.addEventListener('pointerdown |  |
| 85 | document.addEventListener('wheel |  |
| 101 | document.addEventListener('click |  |

## web/pcm.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 21 | signal.addEventListener('abort |  |

## web/presence.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 4 | localStorage.getItem('coast:' |  |
| 5 | localStorage.getItem('coast:alerts' |  |
| 6 | localStorage.setItem('coast:' |  |
| 15 | createElement('button' |  |
| 21 | b.onclick |  |
| 49 | Tide.openDialog | 提醒与陪伴 |
| 51 | createElement('button' |  |
| 55 | b.onclick |  |
| 58 | row('消息提醒' | 消息提醒、回复和主动消息都提醒，系统通知隐藏正文。 |
| 59 | row('活动陪伴' | 活动陪伴、返回潮汐时读取近期使用类别，需系统授权。、识别常用前台应用。 |
| 63 | createElement('button' · perm.onclick | 检查通知权限 |
| 64 | createElement('button' · open.onclick | 使用情况权限 |
| 66 | createElement('button' · test.onclick | 试一下消息提醒、请先打开消息提醒 |
| 110 |  | 小鱼丸 ·  |
| 119 | win.addEventListener('message |  |

## web/shore.mjs

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 6 |  | 灯塔湾 |
| 10 | button | 打水漂 |
| 11 | button · button 收起对话 | 漂流瓶、收起对话、收起 |
| 12 | input 和小鱼丸说话 | 和小鱼丸说话、和她说点什么… |
| 13 | button 发送 | 发送、发送  |
| 14 | button | 和她聊天 |
| 23 |  | 在灯塔湾一起看海 |
| 54 |  | 放入漂流瓶、发送 |
| 55 |  | 只保存在本机，不会发到聊天、随消息发送 ·  |
| 73 | sessionStorage.getItem('tide:last-aside' |  |
| 78 | sessionStorage.setItem('tide:last-aside' |  |
| 154 | localStorage.getItem('tide:last-gift' |  |
| 158 | localStorage.getItem('tide:shells' |  |
| 159 | localStorage.setItem('tide:shells' |  |
| 160 | localStorage.setItem('tide:last-gift' |  |
| 163 |  | 小鱼丸刚送我一枚 |
| 171 |  | 在灯塔湾安静待了一会儿 |
| 179 | toggle('silent-bay' |  |
| 186 | e.key==='Escape' |  |
| 272 |  | 在灯塔湾打水漂，我打了、跳，小鱼丸打了、跳 |

## web/stage-assets/app.mjs

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 7 | window.addEventListener('error | 脚本错误:  |
| 100 | input.addEventListener('pointerdown |  |
| 102 | input.addEventListener('pointerup |  |
| 103 | input.addEventListener('pointercancel |  |
| 104 | input.addEventListener('blur |  |
| 105 | input.oninput |  |
| 119 | input.onchange |  |
| 173 | toggle('active' |  |
| 197 |  | 睡眠中、平静 |
| 212 | toggle('active' |  |
| 260 | label · input need-input-${key} ${key} range ${state.needs[key]} ${c.label} |  |
| 269 | el.addEventListener('click |  |
| 287 | window.addEventListener('physio-line |  |
| 308 |  | 消除动作 |
| 313 | createElement('button' |  |
| 314 | b.onclick |  |
| 358 |  | 去聊天 |
| 359 | createElement('button' |  |
| 362 |  | 把状态填进聊天草稿 |
| 363 | reference.onclick |  |
| 374 | window.addEventListener('physio-context |  |
| 375 | window.addEventListener('physio-say-prompt |  |
| 376 | document.addEventListener('keydown |  |
| 377 | e.key==='/' |  |
| 380 |  | 消除动作、清除表情 |
| 381 | createElement('button' |  |
| 388 | createElement('button' |  |
| 389 | b.onclick |  |
| 403 |  | 露胸口 |
| 404 |  | 盖胸口 |
| 405 |  | 出尾巴 |
| 406 |  | 收尾巴 |
| 407 |  | 全部还原 |
| 411 |  | 万圣节舞蹈、跳舞失败 |
| 412 |  | 无名小舞蹈 |
| 413 |  | 比心小舞蹈 |
| 414 |  | 左右摇、跳舞失败 |
| 415 |  | 律动、跳舞失败 |
| 416 |  | 消除舞蹈、已停舞 |
| 419 |  | 自然、视线 · 自然 |
| 420 |  | 头为主、视线 · 头为主 |
| 421 |  | 全身、视线 · 全身 |
| 424 |  | 物理开、物理已开 |
| 425 |  | 全部冻结、物理已冻 |
| 426 |  | 强度 50 |
| 427 |  | 强度 85、摸脸更跟手 |
| 428 |  | 风力 0 |
| 429 |  | 风力 60、发丝有风 |
| 430 |  | 缩放复位、缩放 100% |
| 435 | createElement('input' | 回车发送，她头顶冒气泡 |
| 436 | createElement('button' | 发送 |
| 438 | sayBtn.onclick · sayInput.addEventListener('keydown · e.key==='Enter' |  |
| 445 | createElement('button' |  |
| 446 | b.onclick |  |
| 464 | createElement('button' | 回到待机 |
| 465 | b.onclick | 待机恢复失败、已回到待机 |
| 473 | createElement('button' |  |
| 474 | b.onclick |  |
| 493 | $('period-preview').onclick | 经期第 2 天 |
| 494 | $('toggle-time').onclick |  |
| 495 | $('skip-time').onclick | 时间推进 30 分钟 |
| 496 | $('speed').onchange |  |
| 497 | $('save').onclick | 保存失败、已保存 |
| 498 | $('clear-log').onclick | 连接模式保留记录 |
| 499 | $('reset').onclick · confirm('重置所有模拟数值？' | 重置所有模拟数值？、已恢复初始状态 |
| 500 | $('open-settings').onclick · $('settings-dialog').showModal |  |
| 511 |  | 视线 ·  |
| 515 | $('cycle-length').onchange |  |
| 516 | $('bleed-days').onchange |  |
| 517 | $('auto-cycle').onchange |  |
| 518 | $('export-state').onclick · createElement('a' | 小鱼丸-身体状态.json |
| 519 | $('import-state').onchange | 已导入状态、状态已导入、文件格式不正确 |
| 520 | dialog.addEventListener('click |  |
| 531 |  | 平静 |
| 544 |  | 最近聊天 ·  |
| 545 |  | 不适、平稳 |
| 557 |  | 火大、记仇中、平静 |
| 574 | toggle('disabled' |  |
| 579 |  | 放松 |
| 593 | row('睡眠压' · row('体温' · row('免疫' · row('疼痛' · row('雌激素' · row('孕激素' · row('血糖' | 睡眠压、体温、免疫、疼痛、雌激素、孕激素、血糖 |
| 594 | row('多巴胺' · row('催产素' · row('皮质醇' · row('血清素' · row('去甲肾' · row('内啡肽' · row('褪黑素' | 多巴胺、催产素、皮质醇、血清素、去甲肾、内啡肽、褪黑素 |
| 596 | row('CRH' · row('ACTH' · row('肾上腺素' · row('乙酰胆碱' · row('胰岛素' · row('胰高血糖素' · row('抗利尿激素' · row('LH · 黄体生成素' · row('FSH · 卵泡刺激素' · row('hCG' | 肾上腺素、乙酰胆碱、胰岛素、胰高血糖素、抗利尿激素、LH · 黄体生成素、FSH · 卵泡刺激素 |
| 602 |  | 暂停、继续 |
| 612 | b.addEventListener('click |  |
| 630 | btn.addEventListener('click |  |
| 635 | window.addEventListener('physio-lac |  |
| 638 |  | 中、双 |
| 661 | btn.addEventListener('click |  |
| 664 |  | 内射、操她、灌满、肛交、口交、骑乘、后入、释放、安抚 |
| 674 | parent.addEventListener('chaoxi-physio-change |  |
| 675 | window.addEventListener('pagehide |  |
| 689 | document.addEventListener('visibilitychange |  |
| 690 | window.addEventListener('pagehide |  |
| 696 | toggle('active' |  |
| 697 | localStorage.setItem('xyw-board' |  |
| 701 | b.addEventListener('click |  |
| 709 | $('open-uterus').onclick |  |
| 710 | $('open-uterus-level').onclick · $('open-uterus').onclick |  |
| 711 | localStorage.getItem('xyw-board' |  |
| 713 | $('stop-actions').onclick | 已消除动作 |
| 714 | $('quick-reset-expr').onclick | 已清除表情 |
| 715 | $('open-stage-console').onclick |  |
| 720 | $('console-stop-actions').onclick | 已消除动作 |
| 721 | $('console-reset-expr').onclick | 已清除表情 |
| 723 | $('console-stop-motion').onclick | 已消除舞蹈 |
| 727 | $('period-preview').addEventListener('click |  |

## web/stage-assets/avatar.mjs

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 117 | document.addEventListener('visibilitychange |  |
| 174 | stage.addEventListener('pointermove |  |
| 200 | stage.addEventListener('pointerleave |  |
| 205 | window.addEventListener('blur |  |
| 206 | stage.addEventListener('pointerdown |  |
| 220 | stage.addEventListener('pointerup |  |
| 235 | stage.addEventListener('pointercancel |  |
| 236 | stage.addEventListener('lostpointercapture |  |
| 237 | stage.addEventListener('wheel |  |
| 244 | stage.addEventListener('contextmenu |  |
| 248 | stage.addEventListener('dblclick |  |
| 710 | createElement('button' |  |
| 711 |  | 播放舞蹈音乐 |
| 714 | button.addEventListener('pointerdown |  |
| 715 | button.onclick |  |
| 828 |  | 摸胸口 |
| 947 |  | 前倾 |

## web/stage-assets/engine.mjs

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 9 |  | 尿意 |
| 10 |  | 便意 |
| 11 |  | 饥饿 |
| 12 |  | 口渴 |
| 13 |  | 困倦 |
| 14 |  | 经期不适 |
| 15 |  | 害羞 |
| 16 |  | 紧张 |
| 17 |  | 心瞳表情 |
| 18 |  | 愉悦 |
| 19 |  | 疼痛、生病 |
| 20 |  | 生气、记仇 |
| 21 |  | 害怕、担心、不安 |
| 79 |  | 中、双 |
| 114 |  | 内射、射进来了，里面还热着 |
| 115 |  | 操她、操到腿软，里面全是你的 |
| 116 |  | 灌满、灌满了一肚子，一动就往外流 |
| 117 |  | 肛交、后面被撑开了，腿在抖 |
| 118 |  | 口交、含在嘴里，喉咙发酸 |
| 119 |  | 骑乘、骑在上面，腰停不下来 |
| 120 |  | 后入、趴着被顶，抓不住床单 |
| 121 |  | 释放、放出来了，腿还在抖 |
| 122 |  | 安抚、被哄软了，慢慢贴着你 |
| 123 |  | 对话升温 |
| 124 |  | 对话降温 |
| 129 |  | 事件 |
| 247 |  | 饮水 300 ml、进食、小便 · 尿意缓解、排便 · 腹部放松、休息、睡眠 2 小时、醒来、保暖休息、放松、摸摸头、招手、伸展、清除怀孕状态 |

## web/stage-assets/lactation.mjs

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 117 |  | 中、双 |

## web/stage-assets/lines.mjs

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 161 |  | 停了，别急着拔。、手拿开，我还张着。、流冷汗 |

## web/stage-assets/physiology.mjs

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 80 |  | 升温区 |
| 81 |  | 稳定区 |
| 82 |  | 溢出区 |
| 83 |  | 临界区 |

## web/stage-assets/presence.mjs

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 6 | localStorage.getItem('tide:afterglow' |  |
| 26 | localStorage.setItem('tide:afterglow' |  |

## web/stage-assets/studio.html

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 3 |  | 小鱼丸 · 生命状态 |
| 7 | a ./ · button open-stage-console · button save · button open-settings | 生命状态、本地模拟、表情动作、保存、设置 |
| 11 |  | 个体、模型准备中 |
| 12 |  | 大肥鱼 Live2D 预览、平静 |
| 17 | input stage-chat-input · button submit | 对她说点什么…、说 |
| 23 | button button all | 全部 |
| 24 | button button status | 状态 |
| 25 | button button anatomy | 子宫 |
| 26 | button button body | 身体 |
| 27 | button button intimate | 亲密 |
| 28 | button button neuro | 神经 |
| 29 | button button stage | 舞台 |
| 33 |  | 子宫正面剖视、卵泡期 |
| 37 |  | 查看解剖部位 |
| 38 | button button lining | 子宫内膜 |
| 39 | button button body | 子宫肌层 |
| 40 | button button cervix | 宫颈 |
| 41 | button button ovary | 卵巢 |
| 42 | button button tube | 输卵管 |
| 44 |  | 覆盖子宫腔内表面，随周期增厚、分泌或脱落。 |
| 45 | label | 剧情液位  |
| 46 | input cav-storage range 0 |  |
| 51 |  | 表情 · 动作 · 舞蹈、点一项立即生效 |
| 52 |  | 当前感受、平稳、平静、放松 |
| 53 | label · input cycle-slider range 12 · button period-preview · button open-uterus button | 生理周期、卵泡期、日 、雌激素 、孕激素 、周期、经期、查看子宫 |
| 54 |  | 怒气 · 记仇、平静、怒气、记仇 |
| 55 | label · input preg-week-slider range 3 · button conceive conceive-button · button set-pregnant · button clear-pregnancy | 受孕 · 怀孕、未孕、周、易孕窗口外、易孕指数 、孕周 、尝试受孕、设怀孕、清除 |
| 56 |  | 体征、模拟、心率、体温、呼吸、血压、血糖、代谢 |
| 58 |  | 当前互动、随场景变化 |
| 69 | label · input cav-storage-intimate range 0 · button open-uterus-level button | 储存量 · 剧情、剧情液位、查看子宫剖视、低、中、高、接近满、液位、液位分区、剧情热度、液位衰减 |
| 70 | input cav-desire 欲望指数 range 62 | 欲望 · 剧情、欲望指数 |
| 71 | label · input lac-left-slider range 0 · input lac-right-slider range 0 · input lac-hard-slider range 0 · input checkbox lac-on · button button feel · button button rub · button button suck · button button nurse · button button squeeze | 泌乳 · 手动场景、平静、左奶、右奶、胀感、出奶、1 档、左 、右 、胀感 、 开启泌乳、左 0% 右 0%、揉胸、揉开硬块、吸吮、喝奶、挤奶 |
| 72 |  | 身体感受、拖动 |
| 73 | button eat · button drink · button urinate · button defecate · button rest · button sleep · button warm warm-button · button calm · button pat | 消化 · 代谢 · 排泄、代谢 1.00x、进食、饮水、小便、排便、休息、睡眠、保暖、放松、摸头 |
| 74 | button button intimate · button button fuck · button button fill · button button anal · button button oral · button button ride · button button doggy · button button relief · button button soothe | 亲密 · 维系、剧情互动、距上次释放、维系时长、内射、操她、灌满、肛交、口交、骑乘、后入、释放、安抚 |
| 75 |  | 体内环境 |
| 76 |  | 神经 · 激素、相对指数 |
| 77 |  | 分级调节、稳定 |
| 78 | button button 0 · button button 1 · button button 2 | 互动状态、中液位、储存量、清空、半量、满量、欲望、剧情热度、距上次液位上升、暂无事件、亲密事件 |
| 83 | button toggle-time · button skip-time · label · select speed · option 1 · option 5 · option 15 · button clear-log · button reset | 暂停、+30分、速度 、暂无事件、本地、清事件、重置 |
| 84 | dialog settings-dialog · button 关闭设置 · label · input motion range 100 · select gaze-mode · option natural · option head · option full · input physics-strength range 50 · input physics-wind range 0 · input checkbox physics-enabled · input cycle-length number 28 · input bleed-days number 5 · input cav-absorb number 4 · input checkbox auto-cycle · input checkbox cav-desire-decay · button export-state · input file import-state | 控制台设置、关闭设置、关闭、跟随幅度 、视线跟随 、自然（头略大于身）、头为主、全身、物理强度 、风力 、 启用 Live2D 物理、周期长度 、 天、经期天数 、剧情液位衰减速率 、 随模拟时间推进周期、 欲望随时间缓慢回落、导出状态、导入状态 |
| 85 | dialog stage-console · button cancel · button button console-stop-actions · button button console-reset-expr · button button console-stop-motion | 表情 · 动作 · 装扮、关闭、舞蹈 · 表情 · 装扮、消除动作、清除表情、消除舞蹈 |

## web/stage-assets/uterus.mjs

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 8 |  | 子宫肌层、平滑肌组成的外壁，包围子宫腔。 |
| 9 |  | 子宫内膜、覆盖子宫腔内表面，随周期增厚、分泌或脱落。 |
| 10 |  | 宫颈、位于子宫下端，宫颈管连通子宫腔与下方通道。 |
| 11 |  | 卵巢、两侧各有一枚，卵泡在卵巢内发育，黄体在排卵后形成。 |
| 12 |  | 输卵管、从子宫上缘向两侧延伸，伞端靠近卵巢。 |
| 121 | button.addEventListener('click |  |

## web/star.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 5 |  | 记忆 |
| 6 |  | 日记 |
| 7 |  | 说说 |
| 302 |  | 这颗星没有正文。 |
| 408 | event.key === '+' · event.key === '=' |  |
| 409 | event.key === '-' |  |
| 410 | event.key === '0' |  |
| 411 | event.key === 'Escape' |  |
| 412 | event.key === 'Enter' |  |

## web/sw.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 2 | self.addEventListener('install |  |
| 3 | self.addEventListener('activate |  |
| 6 | self.addEventListener('fetch |  |

## web/tide-ui.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 5 | el('button' |  |
| 6 | b.onclick |  |
| 27 |  | 首页 |
| 33 | button('和她聊天' | 和她聊天 |
| 34 | button('一起看海' · button('去她的家' | 一起看海、去她的家 |
| 41 |  | / · 天气与光线$/, |
| 43 | button('天气与光线' | 天气与光线 |
| 59 |  | 暂时没能读取近况 |
| 64 |  | 今日穿搭 ·  |
| 128 |  | 加载中 · 、播放中 · 、待机 |
| 159 |  | 取消收藏、收藏 |
| 177 | el('h2' · button('关闭' | 关闭 |
| 182 | document.addEventListener('keydown · e.key==='Escape' |  |
| 186 | el('input' |  |
| 187 |  | 搜索动作、舞蹈或角色表情 |
| 195 | button('停止' · button('恢复待机' | 停止、恢复待机 |
| 199 |  | 全部、最近、收藏 |
| 206 | el('p' | 没找到，换个词试试。、最近、播放后会出现在这里。、点星标收藏喜欢的动作。 |
| 209 | el('h3' | 全部 |
| 213 |  | 首次播放后保存预览 |
| 220 | search.oninput | 全部 |
| 225 | el('p' · el('div' | 正在读衣柜… |
| 230 |  | 常用 |
| 233 |  | 常用、最近、收藏、全部、模型部件 |
| 235 |  | 模型部件 |
| 238 | button('模型加载后重试' | 模型加载后重试 |
| 239 |  | 尾巴、领口装饰 |
| 248 |  | 最近、收藏 |
| 251 |  | 常用 |
| 253 | el('p' | 没有可用套装，请检查衣柜连接。、最近、暂无穿着记录、还没有收藏套装。 |
| 271 | el('small' | 正在穿、换上 |
| 278 | button('开发者设置' | 开发者设置 |
| 279 | el('dialog' |  |
| 280 |  | 性能监测 |
| 283 | el('dd' | 暂不可用 |
| 286 | button('关闭' · panel.showModal | 关闭 |

## web/voice.js

| 行 | 控件或事件 | 标签线索 |
| --- | --- | --- |
| 7 | createElement('button' |  |
| 11 | interrupt.onclick |  |
| 71 | audio.addEventListener('playing |  |
| 72 | audio.addEventListener('pause |  |
| 73 | audio.addEventListener('ended |  |
| 74 | audio.addEventListener('error |  |
| 147 | run.abort.signal.addEventListener('abort |  |
| 207 | run.abort.signal.addEventListener('abort |  |
| 260 |  | 说一句 |
| 284 | ta.oninput |  |
| 291 | createElement('button' |  |
| 295 | b.onclick |  |
| 300 |  | 和小鱼丸语音对话 |
| 304 | label · input checkbox · button |  连续对话 · 自动发送、说一句、挂断 |
| 335 | document.addEventListener('pointerdown |  |
| 336 | document.addEventListener('keydown · e.key==='Escape' |  |
| 337 | document.addEventListener('visibilitychange |  |
| 338 | window.addEventListener('pagehide |  |
