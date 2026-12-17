# 03 · 服装、角色动作与表情

取样于 2026-12-13，路径相对潮汐。只读取现成缓存的目录字段，未请求服务端，未复制穿着记录、详细描述或用户数据。服务器换库后需重新对账。

## 三种不同的身份

1. DESIGN_SPEC §5.2 的万圣节女仆、高冷小海妖、甜心小海妖、圣诞装、睡衣是目标造型。未找到五套一一绑定的模型 ID。唯一核心为 web/stage-assets/model/deepseek/大肥鱼.moc3。Clothes1 至 Clothes5 是同一模型参数，不能当五套服装。avatar.mjs 369–395 固定 1/2/4 为 1/0/1，允许调整 3 领口、5 尾巴。
2. web/app.js 905 起、web/tide-ui.js 224–271 使用 wardrobe、fit、items 与 wardrobe/wear。缓存 _api_wardrobe 含 50 套。下表所有套装均无独立模型路径，不能从同名推断换装外观。server/brain/server.py 559 起和 server/daily_wardrobe.py 有每日决策逻辑，未调用以避免写状态。
3. _api_items 的分类和数量为 panties 25、lingerie 70、top 51、bottom 50、dress 53、hosiery 46、him 23。him 单列为非服装，其他 295 条是衣柜分类条目，同样无模型路径。

| 套装 ID | 显示名 | 模型绑定 |
| --- | --- | --- |
| xyw-outfit-01 | 月白初雪 | 未提供 |
| xyw-outfit-02 | 樱见春风 | 未提供 |
| xyw-outfit-03 | 雾蓝星屑 | 未提供 |
| xyw-outfit-04 | 露水晨光 | 未提供 |
| xyw-outfit-05 | 白桃气泡 | 未提供 |
| xyw-outfit-06 | 云上流岚 | 未提供 |
| xyw-outfit-07 | 藕荷听雨 | 未提供 |
| xyw-outfit-08 | 烟紫琉璃 | 未提供 |
| xyw-outfit-09 | 星河暂歇 | 未提供 |
| xyw-outfit-10 | 丁香微雨 | 未提供 |
| xyw-outfit-11 | 雪落无声 | 未提供 |
| xyw-outfit-12 | 月见草 | 未提供 |
| xyw-outfit-13 | 空青一点 | 未提供 |
| xyw-outfit-14 | 白鸟归林 | 未提供 |
| xyw-outfit-15 | 碎冰蓝 | 未提供 |
| xyw-outfit-16 | 茉白白 | 未提供 |
| xyw-outfit-17 | 花信风 | 未提供 |
| xyw-outfit-18 | 春分半盏 | 未提供 |
| xyw-outfit-19 | 雾蓝初晴 | 未提供 |
| xyw-outfit-20 | 奶杏微光 | 未提供 |
| xyw-outfit-21 | 樱雪半袖 | 未提供 |
| xyw-outfit-22 | 烟灰月光 | 未提供 |
| xyw-outfit-23 | 藕色初语 | 未提供 |
| xyw-outfit-24 | 白桃短卫衣 | 未提供 |
| xyw-outfit-25 | 云灰薄雾 | 未提供 |
| xyw-outfit-26 | 月白叠影 | 未提供 |
| xyw-outfit-27 | 丁香初绽 | 未提供 |
| xyw-outfit-28 | 霜白绒绒 | 未提供 |
| xyw-outfit-29 | 碎光薄衫 | 未提供 |
| xyw-outfit-30 | 空青半裙 | 未提供 |
| xyw-outfit-31 | 春分浅绿 | 未提供 |
| xyw-outfit-32 | 奶白轻语 | 未提供 |
| xyw-outfit-33 | 月影薄纱 | 未提供 |
| xyw-outfit-34 | 樱粉软绒 | 未提供 |
| xyw-outfit-35 | 烟紫薄衫 | 未提供 |
| xyw-outfit-36 | 露水白 | 未提供 |
| xyw-outfit-37 | 藕荷薄雾 | 未提供 |
| xyw-outfit-38 | 星屑短衫 | 未提供 |
| xyw-outfit-39 | 云上薄针织 | 未提供 |
| xyw-outfit-40 | 白桃薄纱 | 未提供 |
| xyw-outfit-41 | 裙·月白 | 未提供 |
| xyw-outfit-42 | 裙·樱见 | 未提供 |
| xyw-outfit-43 | 裙·雾蓝 | 未提供 |
| xyw-outfit-44 | 裙·霜白 | 未提供 |
| xyw-outfit-45 | 裙·烟紫 | 未提供 |
| xyw-outfit-46 | 裙·丁香 | 未提供 |
| xyw-outfit-47 | 裙·空青 | 未提供 |
| xyw-outfit-48 | 裙·花信 | 未提供 |
| xyw-outfit-49 | 裙·露水 | 未提供 |
| xyw-outfit-50 | 裙·春分 | 未提供 |

## Live2D 清单

下表相对 web/stage-assets/model/。以 avatar.mjs 58、398–432 的主清单和静态过滤为准。“开放”只指可进入目录，未验证 SDK 播放。Outfit 还经过 520、569 附近参数逻辑。full 供回退读取，不累加。聊天表情包属于独立消息资源。

### Model.model3.json

| 组 | 登记 | 按规则开放 |
| --- | --- | --- |
| Idle | 1 | 1 |
| Tap | 1 | 1 |
| Talk | 3 | 3 |
| Outfit | 12 | 5 |
| Emotion | 12 | 12 |
| Hand | 6 | 6 |
| Custom | 1 | 1 |
| Dance | 2 | 2 |
| Expressions | 31 | 18 |

| 类别与原索引 | 原名 | 用途 | 相对路径 | 检查 |
| --- | --- | --- | --- | --- |
| Moc |  | 资源 | deepseek/大肥鱼.moc3 | 在盘 |
| Textures |  | 资源 | deepseek/大肥鱼.2048/texture_00.webp | 在盘 |
| Textures |  | 资源 | deepseek/大肥鱼.2048/texture_01.webp | 在盘 |
| Textures |  | 资源 | deepseek/大肥鱼.2048/texture_02.webp | 在盘 |
| Textures |  | 资源 | deepseek/大肥鱼.2048/texture_03.webp | 在盘 |
| Textures |  | 资源 | deepseek/大肥鱼.2048/texture_04.webp | 在盘 |
| Physics |  | 资源 | deepseek/大肥鱼.physics3.json | 在盘 |
| DisplayInfo |  | 资源 | deepseek/大肥鱼.cdi3.json | 在盘 |
| Idle 0 | IDLE | 开放 | deepseek/Animation/IDLE.motion3.json | 在盘 |
| Tap 0 | 摸头 | 开放 | deepseek/Animation/摸头.motion3.json | 在盘 |
| Talk 0 | 正常说话-狗尾草 | 开放 | deepseek/Animation/正常说话-狗尾草.motion3.json | 在盘 |
| Talk 1 | 正常说话-抚胸 | 开放 | deepseek/Animation/正常说话-抚胸.motion3.json | 在盘 |
| Talk 2 | 正常说话-食指 | 开放 | deepseek/Animation/正常说话-食指.motion3.json | 在盘 |
| Outfit 0 | 换装-长裙 | 过滤 | deepseek/Animation/换装-长裙.motion3.json | 在盘 |
| Outfit 1 | 换装-中号 | 过滤 | deepseek/Animation/换装-中号.motion3.json | 在盘 |
| Outfit 2 | 换装-小号 | 过滤 | deepseek/Animation/换装-小号.motion3.json | 在盘 |
| Outfit 3 | 换装-大号 | 过滤 | deepseek/Animation/换装-大号.motion3.json | 在盘 |
| Outfit 4 | 换装-脱鞋 | 过滤 | deepseek/Animation/换装-脱鞋.motion3.json | 在盘 |
| Outfit 5 | 换装-尾巴开关 | 开放 | deepseek/Animation/换装-尾巴开关.motion3.json | 在盘 |
| Outfit 6 | 换装-胸口衣服 | 开放 | deepseek/Animation/换装-胸口衣服.motion3.json | 在盘 |
| Outfit 7 | 换装-全部还原 | 开放 | deepseek/Animation/换装-全部还原.motion3.json | 在盘 |
| Outfit 8 | 换装-穿鞋 | 过滤 | deepseek/Animation/换装-穿鞋.motion3.json | 在盘 |
| Outfit 9 | 换装-短裙 | 过滤 | deepseek/Animation/换装-短裙.motion3.json | 在盘 |
| Outfit 10 | 换装-放出尾巴 | 开放 | deepseek/Animation/换装-放出尾巴.motion3.json | 在盘 |
| Outfit 11 | 换装-换回胸口衣服 | 开放 | deepseek/Animation/换装-换回胸口衣服.motion3.json | 在盘 |
| Emotion 0 | 情绪-开心-1 | 开放 | deepseek/Animation/情绪-开心-1.motion3.json | 在盘 |
| Emotion 1 | 情绪-害羞-1 | 开放 | deepseek/Animation/情绪-害羞-1.motion3.json | 在盘 |
| Emotion 2 | 情绪-生气-2 | 开放 | deepseek/Animation/情绪-生气-2.motion3.json | 在盘 |
| Emotion 3 | 情绪-生气-1 | 开放 | deepseek/Animation/情绪-生气-1.motion3.json | 在盘 |
| Emotion 4 | 情绪-惊讶-1 | 开放 | deepseek/Animation/情绪-惊讶-1.motion3.json | 在盘 |
| Emotion 5 | 情绪-尴尬-2 | 开放 | deepseek/Animation/情绪-尴尬-2.motion3.json | 在盘 |
| Emotion 6 | 情绪-心动-1 | 开放 | deepseek/Animation/情绪-心动-1.motion3.json | 在盘 |
| Emotion 7 | 情绪-调皮-1 | 开放 | deepseek/Animation/情绪-调皮-1.motion3.json | 在盘 |
| Emotion 8 | 情绪-生气-3 | 开放 | deepseek/Animation/情绪-生气-3.motion3.json | 在盘 |
| Emotion 9 | 情绪-温柔-1 | 开放 | deepseek/Animation/情绪-温柔-1.motion3.json | 在盘 |
| Emotion 10 | 情绪-难过-1 | 开放 | deepseek/Animation/情绪-难过-1.motion3.json | 在盘 |
| Emotion 11 | 情绪-尴尬-1 | 开放 | deepseek/Animation/情绪-尴尬-1.motion3.json | 在盘 |
| Hand 0 | 默认手切举手 | 开放 | deepseek/Animation/默认手切举手.motion3.json | 在盘 |
| Hand 1 | 举手切默认手 | 开放 | deepseek/Animation/举手切默认手.motion3.json | 在盘 |
| Hand 2 | 狗尾草切换出来 | 开放 | deepseek/Animation/狗尾草切换出来.motion3.json | 在盘 |
| Hand 3 | 狗尾草切回默认手 | 开放 | deepseek/Animation/狗尾草切回默认手.motion3.json | 在盘 |
| Hand 4 | 竖手指切出来动画 | 开放 | deepseek/Animation/竖手指切出来动画.motion3.json | 在盘 |
| Hand 5 | 竖手指切回默认 | 开放 | deepseek/Animation/竖手指切回默认.motion3.json | 在盘 |
| Custom 0 | 脱捕 | 开放 | deepseek/Animation/脱捕.motion3.json | 在盘 |
| Dance 0 | 跳舞-左右摇 | 开放 | deepseek/Animation/跳舞-左右摇.motion3.json | 在盘 |
| Dance 1 | 跳舞-律动 | 开放 | deepseek/Animation/跳舞-律动.motion3.json | 在盘 |
| Expressions 0 | neutral | 过滤 | deepseek/Exp3/大号.exp3.json | 在盘 |
| Expressions 1 | 脸红 | 开放 | deepseek/Exp3/脸红.exp3.json | 在盘 |
| Expressions 2 | 爱心眼 | 开放 | deepseek/Exp3/爱心眼.exp3.json | 在盘 |
| Expressions 3 | 圈圈眼 | 开放 | deepseek/Exp3/圈圈眼.exp3.json | 在盘 |
| Expressions 4 | 屑屑眼 | 开放 | deepseek/Exp3/屑屑眼.exp3.json | 在盘 |
| Expressions 5 | ＞＜ | 开放 | deepseek/Exp3/＞＜.exp3.json | 在盘 |
| Expressions 6 | 流泪 | 开放 | deepseek/Exp3/流泪.exp3.json | 在盘 |
| Expressions 7 | 流冷汗 | 开放 | deepseek/Exp3/流冷汗.exp3.json | 在盘 |
| Expressions 8 | 黑脸 | 开放 | deepseek/Exp3/黑脸.exp3.json | 在盘 |
| Expressions 9 | 兔牙 | 开放 | deepseek/Exp3/兔牙.exp3.json | 在盘 |
| Expressions 10 | 加载 | 开放 | deepseek/Exp3/加载.exp3.json | 在盘 |
| Expressions 11 | 钢盆 | 开放 | deepseek/Exp3/钢盆.exp3.json | 在盘 |
| Expressions 12 | 黑框眼镜 | 开放 | deepseek/Exp3/黑框眼镜.exp3.json | 在盘 |
| Expressions 13 | 单片眼镜 | 开放 | deepseek/Exp3/单片眼镜.exp3.json | 在盘 |
| Expressions 14 | 竖食指开 | 开放 | deepseek/Exp3/竖食指开.exp3.json | 在盘 |
| Expressions 15 | 竖食指关 | 开放 | deepseek/Exp3/竖食指关.exp3.json | 在盘 |
| Expressions 16 | 前倾 | 开放 | deepseek/Exp3/前倾.exp3.json | 在盘 |
| Expressions 17 | 中号 | 过滤 | deepseek/Exp3/中号.exp3.json | 在盘 |
| Expressions 18 | 小号 | 过滤 | deepseek/Exp3/小号.exp3.json | 在盘 |
| Expressions 19 | 大号 | 过滤 | deepseek/Exp3/大号.exp3.json | 在盘 |
| Expressions 20 | 默认体型 | 过滤 | deepseek/Exp3/默认体型.exp3.json | 在盘 |
| Expressions 21 | 体型1 | 过滤 | deepseek/Exp3/体型1.exp3.json | 在盘 |
| Expressions 22 | 体型2 | 过滤 | deepseek/Exp3/体型2.exp3.json | 在盘 |
| Expressions 23 | 尾巴开关 | 开放 | deepseek/Exp3/尾巴开关.exp3.json | 在盘 |
| Expressions 24 | 胸口衣服 | 开放 | deepseek/Exp3/胸口衣服.exp3.json | 在盘 |
| Expressions 25 | 脱鞋 | 过滤 | deepseek/Exp3/脱鞋.exp3.json | 在盘 |
| Expressions 26 | 裙子切换 | 过滤 | deepseek/Exp3/裙子切换.exp3.json | 在盘 |
| Expressions 27 | smile | 过滤 | deepseek/Exp3/爱心眼.exp3.json | 在盘 |
| Expressions 28 | angry | 过滤 | deepseek/Exp3/黑脸.exp3.json | 在盘 |
| Expressions 29 | troubled | 过滤 | deepseek/Exp3/＞＜.exp3.json | 在盘 |
| Expressions 30 | blush | 过滤 | deepseek/Exp3/脸红.exp3.json | 在盘 |

### Model.full.model3.json

| 组 | 登记 | 按规则开放 |
| --- | --- | --- |
| Idle | 2 | 2 |
| Tap | 1 | 1 |
| Talk | 3 | 3 |
| Outfit | 12 | 5 |
| Emotion | 12 | 12 |
| Hand | 6 | 6 |
| Custom | 1 | 1 |
| Dance | 2 | 2 |
| Expressions | 31 | 18 |

| 类别与原索引 | 原名 | 用途 | 相对路径 | 检查 |
| --- | --- | --- | --- | --- |
| Moc |  | 资源 | deepseek/大肥鱼.moc3 | 在盘 |
| Textures |  | 资源 | deepseek/大肥鱼.2048/texture_00.png | 在盘 |
| Textures |  | 资源 | deepseek/大肥鱼.2048/texture_01.png | 在盘 |
| Textures |  | 资源 | deepseek/大肥鱼.2048/texture_02.png | 在盘 |
| Textures |  | 资源 | deepseek/大肥鱼.2048/texture_03.png | 在盘 |
| Textures |  | 资源 | deepseek/大肥鱼.2048/texture_04.png | 在盘 |
| Physics |  | 资源 | deepseek/大肥鱼.physics3.json | 在盘 |
| DisplayInfo |  | 资源 | deepseek/大肥鱼.cdi3.json | 在盘 |
| Idle 0 | 待机 | 开放 | deepseek/Animation/待机.motion3.json | 在盘 |
| Idle 1 | IDLE | 开放 | deepseek/Animation/IDLE.motion3.json | 在盘 |
| Tap 0 | 摸头 | 开放 | deepseek/Animation/摸头.motion3.json | 在盘 |
| Talk 0 | 正常说话-狗尾草 | 开放 | deepseek/Animation/正常说话-狗尾草.motion3.json | 在盘 |
| Talk 1 | 正常说话-抚胸 | 开放 | deepseek/Animation/正常说话-抚胸.motion3.json | 在盘 |
| Talk 2 | 正常说话-食指 | 开放 | deepseek/Animation/正常说话-食指.motion3.json | 在盘 |
| Outfit 0 | 换装-长裙 | 过滤 | deepseek/Animation/换装-长裙.motion3.json | 在盘 |
| Outfit 1 | 换装-中号 | 过滤 | deepseek/Animation/换装-中号.motion3.json | 在盘 |
| Outfit 2 | 换装-小号 | 过滤 | deepseek/Animation/换装-小号.motion3.json | 在盘 |
| Outfit 3 | 换装-大号 | 过滤 | deepseek/Animation/换装-大号.motion3.json | 在盘 |
| Outfit 4 | 换装-脱鞋 | 过滤 | deepseek/Animation/换装-脱鞋.motion3.json | 在盘 |
| Outfit 5 | 换装-尾巴开关 | 开放 | deepseek/Animation/换装-尾巴开关.motion3.json | 在盘 |
| Outfit 6 | 换装-胸口衣服 | 开放 | deepseek/Animation/换装-胸口衣服.motion3.json | 在盘 |
| Outfit 7 | 换装-全部还原 | 开放 | deepseek/Animation/换装-全部还原.motion3.json | 在盘 |
| Outfit 8 | 换装-穿鞋 | 过滤 | deepseek/Animation/换装-穿鞋.motion3.json | 在盘 |
| Outfit 9 | 换装-短裙 | 过滤 | deepseek/Animation/换装-短裙.motion3.json | 在盘 |
| Outfit 10 | 换装-放出尾巴 | 开放 | deepseek/Animation/换装-放出尾巴.motion3.json | 在盘 |
| Outfit 11 | 换装-换回胸口衣服 | 开放 | deepseek/Animation/换装-换回胸口衣服.motion3.json | 在盘 |
| Emotion 0 | 情绪-开心-1 | 开放 | deepseek/Animation/情绪-开心-1.motion3.json | 在盘 |
| Emotion 1 | 情绪-害羞-1 | 开放 | deepseek/Animation/情绪-害羞-1.motion3.json | 在盘 |
| Emotion 2 | 情绪-生气-2 | 开放 | deepseek/Animation/情绪-生气-2.motion3.json | 在盘 |
| Emotion 3 | 情绪-生气-1 | 开放 | deepseek/Animation/情绪-生气-1.motion3.json | 在盘 |
| Emotion 4 | 情绪-惊讶-1 | 开放 | deepseek/Animation/情绪-惊讶-1.motion3.json | 在盘 |
| Emotion 5 | 情绪-尴尬-2 | 开放 | deepseek/Animation/情绪-尴尬-2.motion3.json | 在盘 |
| Emotion 6 | 情绪-心动-1 | 开放 | deepseek/Animation/情绪-心动-1.motion3.json | 在盘 |
| Emotion 7 | 情绪-调皮-1 | 开放 | deepseek/Animation/情绪-调皮-1.motion3.json | 在盘 |
| Emotion 8 | 情绪-生气-3 | 开放 | deepseek/Animation/情绪-生气-3.motion3.json | 在盘 |
| Emotion 9 | 情绪-温柔-1 | 开放 | deepseek/Animation/情绪-温柔-1.motion3.json | 在盘 |
| Emotion 10 | 情绪-难过-1 | 开放 | deepseek/Animation/情绪-难过-1.motion3.json | 在盘 |
| Emotion 11 | 情绪-尴尬-1 | 开放 | deepseek/Animation/情绪-尴尬-1.motion3.json | 在盘 |
| Hand 0 | 默认手切举手 | 开放 | deepseek/Animation/默认手切举手.motion3.json | 在盘 |
| Hand 1 | 举手切默认手 | 开放 | deepseek/Animation/举手切默认手.motion3.json | 在盘 |
| Hand 2 | 狗尾草切换出来 | 开放 | deepseek/Animation/狗尾草切换出来.motion3.json | 在盘 |
| Hand 3 | 狗尾草切回默认手 | 开放 | deepseek/Animation/狗尾草切回默认手.motion3.json | 在盘 |
| Hand 4 | 竖手指切出来动画 | 开放 | deepseek/Animation/竖手指切出来动画.motion3.json | 在盘 |
| Hand 5 | 竖手指切回默认 | 开放 | deepseek/Animation/竖手指切回默认.motion3.json | 在盘 |
| Custom 0 | 脱捕 | 开放 | deepseek/Animation/脱捕.motion3.json | 在盘 |
| Dance 0 | 跳舞-左右摇 | 开放 | deepseek/Animation/跳舞-左右摇.motion3.json | 在盘 |
| Dance 1 | 跳舞-律动 | 开放 | deepseek/Animation/跳舞-律动.motion3.json | 在盘 |
| Expressions 0 | neutral | 过滤 | deepseek/Exp3/大号.exp3.json | 在盘 |
| Expressions 1 | 脸红 | 开放 | deepseek/Exp3/脸红.exp3.json | 在盘 |
| Expressions 2 | 爱心眼 | 开放 | deepseek/Exp3/爱心眼.exp3.json | 在盘 |
| Expressions 3 | 圈圈眼 | 开放 | deepseek/Exp3/圈圈眼.exp3.json | 在盘 |
| Expressions 4 | 屑屑眼 | 开放 | deepseek/Exp3/屑屑眼.exp3.json | 在盘 |
| Expressions 5 | ＞＜ | 开放 | deepseek/Exp3/＞＜.exp3.json | 在盘 |
| Expressions 6 | 流泪 | 开放 | deepseek/Exp3/流泪.exp3.json | 在盘 |
| Expressions 7 | 流冷汗 | 开放 | deepseek/Exp3/流冷汗.exp3.json | 在盘 |
| Expressions 8 | 黑脸 | 开放 | deepseek/Exp3/黑脸.exp3.json | 在盘 |
| Expressions 9 | 兔牙 | 开放 | deepseek/Exp3/兔牙.exp3.json | 在盘 |
| Expressions 10 | 加载 | 开放 | deepseek/Exp3/加载.exp3.json | 在盘 |
| Expressions 11 | 钢盆 | 开放 | deepseek/Exp3/钢盆.exp3.json | 在盘 |
| Expressions 12 | 黑框眼镜 | 开放 | deepseek/Exp3/黑框眼镜.exp3.json | 在盘 |
| Expressions 13 | 单片眼镜 | 开放 | deepseek/Exp3/单片眼镜.exp3.json | 在盘 |
| Expressions 14 | 竖食指开 | 开放 | deepseek/Exp3/竖食指开.exp3.json | 在盘 |
| Expressions 15 | 竖食指关 | 开放 | deepseek/Exp3/竖食指关.exp3.json | 在盘 |
| Expressions 16 | 前倾 | 开放 | deepseek/Exp3/前倾.exp3.json | 在盘 |
| Expressions 17 | 中号 | 过滤 | deepseek/Exp3/中号.exp3.json | 在盘 |
| Expressions 18 | 小号 | 过滤 | deepseek/Exp3/小号.exp3.json | 在盘 |
| Expressions 19 | 大号 | 过滤 | deepseek/Exp3/大号.exp3.json | 在盘 |
| Expressions 20 | 默认体型 | 过滤 | deepseek/Exp3/默认体型.exp3.json | 在盘 |
| Expressions 21 | 体型1 | 过滤 | deepseek/Exp3/体型1.exp3.json | 在盘 |
| Expressions 22 | 体型2 | 过滤 | deepseek/Exp3/体型2.exp3.json | 在盘 |
| Expressions 23 | 尾巴开关 | 开放 | deepseek/Exp3/尾巴开关.exp3.json | 在盘 |
| Expressions 24 | 胸口衣服 | 开放 | deepseek/Exp3/胸口衣服.exp3.json | 在盘 |
| Expressions 25 | 脱鞋 | 过滤 | deepseek/Exp3/脱鞋.exp3.json | 在盘 |
| Expressions 26 | 裙子切换 | 过滤 | deepseek/Exp3/裙子切换.exp3.json | 在盘 |
| Expressions 27 | smile | 过滤 | deepseek/Exp3/爱心眼.exp3.json | 在盘 |
| Expressions 28 | angry | 过滤 | deepseek/Exp3/黑脸.exp3.json | 在盘 |
| Expressions 29 | troubled | 过滤 | deepseek/Exp3/＞＜.exp3.json | 在盘 |
| Expressions 30 | blush | 过滤 | deepseek/Exp3/脸红.exp3.json | 在盘 |

## 清单外资源与舞蹈

web/live2d-stage.html 112–115 五个入口。halloween、wuming、bixin 分别使用 dance、dance-wuming、dance-bixin 的 WebM，sway、beat 对应 Cubism Dance 0、1，另有程序摆动（avatar.mjs 646–668、897）。清单外文件包括视频、辅助文件与散件，不自动计入开放动作。

| 其他文件 |
| --- |
| deepseek/dance-bixin.webm |
| deepseek/dance-wuming.webm |
| deepseek/dance.webm |
| deepseek/motion-durations.json |
| deepseek/大肥鱼.png |

## 家园独立 Q 版素材

web/house/official/static/pet.js 选片。以下按视频计数，静态替代帧不重复计数，授权见 web/house/whale/ASSET-LICENSE.md。

| 视频 | 同名 WebP |
| --- | --- |
| web/house/whale/arrival_wave.webm | 在盘 |
| web/house/whale/attentive_listening.webm | 在盘 |
| web/house/whale/big_stretch.webm | 在盘 |
| web/house/whale/breathing.webm | 在盘 |
| web/house/whale/carefree_humming.webm | 在盘 |
| web/house/whale/cheerful_wave.webm | 在盘 |
| web/house/whale/desk_tap.webm | 在盘 |
| web/house/whale/eating_breakfast.webm | 在盘 |
| web/house/whale/eating_dinner.webm | 在盘 |
| web/house/whale/eating_lunch.webm | 在盘 |
| web/house/whale/eating_snacks.webm | 在盘 |
| web/house/whale/floating_steps.webm | 在盘 |
| web/house/whale/gentle_spin.webm | 在盘 |
| web/house/whale/happy_hop.webm | 在盘 |
| web/house/whale/maid_curtsy.webm | 在盘 |
| web/house/whale/mirror_check.webm | 在盘 |
| web/house/whale/morning_brushing.webm | 在盘 |
| web/house/whale/outfit_color_try_on.webm | 在盘 |
| web/house/whale/petting_a_cat.webm | 在盘 |
| web/house/whale/playing_gomoku.webm | 在盘 |
| web/house/whale/quick_nap.webm | 在盘 |
| web/house/whale/shy_surprise.webm | 在盘 |
| web/house/whale/sleepy_yawn.webm | 在盘 |
| web/house/whale/target_point_run.webm | 在盘 |
| web/house/whale/three_ball_juggling.webm | 在盘 |
| web/house/whale/ticklish_giggle.webm | 在盘 |
| web/house/whale/tsundere_pout.webm | 在盘 |
| web/house/whale/whale_bubbles.webm | 在盘 |

## 单品及独立道具索引

| 分类 | 原 ID | 名称 |
| --- | --- | --- |
| panties | p01 | 白露 |
| panties | p02 | 纱中 |
| panties | p03 | 藕心 |
| panties | p04 | 流岚 |
| panties | p05 | 烟线 |
| panties | p06 | 湿地 |
| panties | p07 | 双结 |
| panties | p08 | 桃薄 |
| panties | p09 | 娃娃 |
| panties | p10 | 侧空 |
| panties | p11 | 回看 |
| panties | p12 | 无衬 |
| panties | p13 | 活带 |
| panties | p14 | 薄缝 |
| panties | p15 | 花环 |
| panties | p16 | 黑白边 |
| panties | p17 | 网眼 |
| panties | p18 | 缎带结 |
| panties | p19 | 开缝深 |
| panties | p20 | 双色纱 |
| panties | p21 | 绳结 |
| panties | p22 | 半透棉 |
| panties | p23 | 无痕纱 |
| panties | p24 | 蕾丝开裆 |
| panties | p25 | 细带三根 |
| lingerie | l01 | 全身绳 |
| lingerie | l02 | 拘束带套装 |
| lingerie | l03 | 真空床 |
| lingerie | l04 | 口塞 |
| lingerie | l05 | 拘束衣 |
| lingerie | l06 | 分腿杆 |
| lingerie | l07 | 吊缚带 |
| lingerie | l08 | 项圈牵引 |
| lingerie | l09 | 肛塞·金属 |
| lingerie | l10 | 肛塞·带尾 |
| lingerie | l11 | 扩张器 |
| lingerie | l12 | 跳蛋·有线 |
| lingerie | l13 | 跳蛋·无线 |
| lingerie | l14 | 尿道塞 |
| lingerie | l15 | 假阳具·硅胶 |
| lingerie | l16 | 双头 |
| lingerie | l17 | 乳夹·带链 |
| lingerie | l18 | 乳夹·负重 |
| lingerie | l19 | 阴唇夹 |
| lingerie | l20 | 舌夹 |
| lingerie | l21 | 重物环 |
| lingerie | l22 | 低温蜡 |
| lingerie | l23 | 电击贴片 |
| lingerie | l24 | 开裆连体 |
| lingerie | l25 | 贞操带 |
| lingerie | l26 | 乳环链 |
| lingerie | l27 | 真空装 |
| lingerie | l28 | 透明雨衣 |
| lingerie | l29 | 束缚裙 |
| lingerie | l30 | 链甲装 |
| lingerie | l31 | 充气塞 |
| lingerie | l32 | 全身包裹 |
| lingerie | l33 | 枷锁 |
| lingerie | l34 | 拘束笼 |
| lingerie | l35 | 悬吊钩 |
| lingerie | l36 | 感官剥夺头套 |
| lingerie | l37 | 强制开腿器 |
| lingerie | l38 | 脚镣 |
| lingerie | l39 | 灌肠器 |
| lingerie | l40 | 气囊扩张塞 |
| lingerie | l41 | 中空塞 |
| lingerie | l42 | 双插组合 |
| lingerie | l43 | 前庭球 |
| lingerie | l44 | 尿道串珠 |
| lingerie | l45 | 深喉训练塞 |
| lingerie | l46 | 电击棒 |
| lingerie | l47 | 强力震动环 |
| lingerie | l48 | 电击手套 |
| lingerie | l49 | 冰柱 |
| lingerie | l50 | 全身网衣 |
| lingerie | l51 | 开裆束缚衣 |
| lingerie | l52 | 乳胶手套长袜 |
| lingerie | l53 | 项圈锁链套装 |
| lingerie | l54 | 透明全身衣 |
| lingerie | l56 | 吊颈缚 |
| lingerie | l57 | 手指夹 |
| lingerie | l58 | 足枷 |
| lingerie | l59 | 阴道哑铃 |
| lingerie | l60 | 吸盘支架 |
| lingerie | l61 | 舌压板 |
| lingerie | l62 | 真空吸乳器 |
| lingerie | l63 | 肛内震动 |
| lingerie | l64 | 口枷开口器 |
| lingerie | l65 | 双头链条夹 |
| lingerie | l66 | 宫内球 |
| lingerie | l67 | 蒙眼耳塞套装 |
| lingerie | l68 | 悬吊绑缚网 |
| lingerie | l69 | 尿道扩张串 |
| lingerie | l70 | 冰塞 |
| lingerie | l71 | 强制环 |
| top | t01 | 雾蓝针织 |
| top | t02 | 樱粉泡泡 |
| top | t03 | 奶杏长袖 |
| top | t04 | 白桃短卫衣 |
| top | t05 | 烟灰一字 |
| top | t06 | 月白背心 |
| top | t07 | 藕色系带 |
| top | t08 | 云灰落肩 |
| top | t09 | 银灰透纱 |
| top | t10 | 嫩绿衬衫 |
| top | t11 | 纯白棉麻 |
| top | t12 | 丁香娃娃 |
| top | t13 | 绒面短外套 |
| top | t14 | 奶白蕾丝 |
| top | t15 | 深蓝星点 |
| top | t16 | 樱粉薄纱 |
| top | t17 | V 领薄针织 |
| top | t18 | 月白薄纱 |
| top | t19 | 樱粉绒面 |
| top | t20 | 冰蓝吊带 |
| top | t21 | 雾灰短开衫 |
| top | t22 | 白色蕾丝衬衫 |
| top | t23 | 奶白绒背心 |
| top | t24 | 浅粉网纱T |
| top | t25 | 灰蓝落肩衬衫 |
| top | t26 | 米白露背针织 |
| top | t27 | 深蓝缎带吊带 |
| top | t28 | 杏色荷叶边上衣 |
| top | t29 | 白纱系带上衣 |
| top | t30 | 青灰短卫衣 |
| top | t31 | 藕粉薄毛衣 |
| top | t32 | 纯黑紧身衣 |
| top | t33 | 白棉宽松T |
| top | t34 | 燕麦针织衫 |
| top | t35 | 灰绿衬衫 |
| top | t36 | 白蕾丝吊带 |
| top | t37 | 浅灰背心裙上衣 |
| top | t38 | 粉色薄毛衣 |
| top | t39 | 藏蓝水手领 |
| top | t40 | 米色网眼衫 |
| top | t41 | 白色立领衬衫 |
| top | t42 | 浅紫开衫 |
| top | t43 | 灰白条纹衫 |
| top | t44 | 奶咖套头衫 |
| top | t45 | 白色泡泡袖衫 |
| top | t46 | 深灰高领 |
| top | t47 | 浅蓝牛仔外套 |
| top | t48 | 白色缎面吊带 |
| top | t49 | 薄荷绿针织 |
| top | t50 | 黑色紧身T |
| top | t51 | 奶白荷叶边上衣 |
| bottom | b01 | 奶白纱半裙 |
| bottom | b02 | 百褶短裙 |
| bottom | b03 | 黑色薄纱长裙 |
| bottom | b04 | 青绿半裙 |
| bottom | b05 | 烟紫纱裙 |
| bottom | b06 | 白色短裙 |
| bottom | b07 | 月白三层 |
| bottom | b08 | 丁香纱裙 |
| bottom | b09 | 深蓝渐变 |
| bottom | b10 | 嫩绿长裙 |
| bottom | b11 | 冰蓝吊带裙 |
| bottom | b12 | 米白宽摆 |
| bottom | b13 | 杏色碎花 |
| bottom | b14 | 樱粉纱裙 |
| bottom | b15 | 奶黄软裙 |
| bottom | b16 | 银灰长裙 |
| bottom | b17 | 月白薄纱 |
| bottom | b18 | 烟灰薄纱 |
| bottom | b19 | 白桃纱裙 |
| bottom | b20 | 纯白长裙 |
| bottom | b21 | 白色百褶中裙 |
| bottom | b22 | 奶白纱裙长 |
| bottom | b23 | 浅蓝牛仔短裙 |
| bottom | b24 | 灰格纹短裙 |
| bottom | b25 | 黑色开叉长裙 |
| bottom | b26 | 白色纱质半裙 |
| bottom | b27 | 深蓝鱼尾裙 |
| bottom | b28 | 杏色棉麻长裙 |
| bottom | b29 | 浅紫短纱裙 |
| bottom | b30 | 白色短裤裙 |
| bottom | b31 | 白色纱长裙 |
| bottom | b32 | 灰色针织长裙 |
| bottom | b33 | 浅蓝牛仔长裙 |
| bottom | b34 | 奶咖百褶裙 |
| bottom | b35 | 白色短纱裙 |
| bottom | b36 | 黑色皮短裙 |
| bottom | b37 | 浅粉雪纺长裙 |
| bottom | b38 | 灰色开叉裙 |
| bottom | b39 | 米白层叠裙 |
| bottom | b40 | 深绿绒裙 |
| bottom | b41 | 白色包臀裙 |
| bottom | b42 | 浅杏纱裙 |
| bottom | b43 | 黑色短纱裙 |
| bottom | b44 | 白色鱼尾裙 |
| bottom | b45 | 灰紫长裙 |
| bottom | b46 | 白色短裤 |
| bottom | b47 | 浅棕麂皮裙 |
| bottom | b48 | 奶白直筒裙 |
| bottom | b49 | 深蓝百褶长裙 |
| bottom | b50 | 浅绿纱短裙 |
| dress | d01 | 樱粉睡裙 |
| dress | d02 | 月白睡裙 |
| dress | d03 | 透纱睡裙 |
| dress | d04 | 月白初雪 |
| dress | d05 | 樱见春风 |
| dress | d06 | 雾蓝星屑 |
| dress | d07 | 露水晨光 |
| dress | d08 | 白桃气泡 |
| dress | d09 | 云上流岚 |
| dress | d10 | 藕荷听雨 |
| dress | d11 | 烟紫琉璃 |
| dress | d12 | 星河暂歇 |
| dress | d13 | 丁香微雨 |
| dress | d14 | 雪落无声 |
| dress | d15 | 月见草 |
| dress | d16 | 空青一点 |
| dress | d17 | 白鸟归林 |
| dress | d18 | 碎冰蓝 |
| dress | d19 | 茉白白 |
| dress | d20 | 花信风 |
| dress | d21 | 春分半盏 |
| dress | d22 | 雾笼纱 |
| dress | d23 | 月见晚 |
| dress | d24 | 奶白缎带裙 |
| dress | d25 | 浅蓝纱裙 |
| dress | d26 | 藕粉吊带裙 |
| dress | d27 | 白色衬衫裙 |
| dress | d28 | 灰蓝针织裙 |
| dress | d29 | 米白背心裙 |
| dress | d30 | 黑色吊带长裙 |
| dress | d31 | 浅绿纱裙 |
| dress | d32 | 白纱层叠裙 |
| dress | d33 | 杏色裹身裙 |
| dress | d34 | 深紫绒裙 |
| dress | d35 | 白纱露背裙 |
| dress | d36 | 浅粉纱裙 |
| dress | d37 | 黑色针织裙 |
| dress | d38 | 奶咖绒裙 |
| dress | d39 | 白色露背长裙 |
| dress | d40 | 浅蓝牛仔裙 |
| dress | d41 | 灰绿裹身裙 |
| dress | d42 | 白色吊带长裙 |
| dress | d43 | 深紫薄纱裙 |
| dress | d44 | 米白层叠裙 |
| dress | d45 | 浅灰高领裙 |
| dress | d46 | 白色衬衫长裙 |
| dress | d47 | 浅杏背心裙 |
| dress | d48 | 黑色短纱裙 |
| dress | d49 | 奶白绒长裙 |
| dress | d50 | 浅蓝纱长裙 |
| dress | d51 | 藕色针织裙 |
| dress | d52 | 白色短吊带裙 |
| dress | d53 | 灰格纹裙 |
| hosiery | h01 | 蕾丝边短袜 |
| hosiery | h02 | 荷叶边短袜 |
| hosiery | h03 | 缎带短袜 |
| hosiery | h04 | 珍珠链短袜 |
| hosiery | h05 | 小铃铛短袜 |
| hosiery | h06 | 绒球短袜 |
| hosiery | h07 | 刺绣短袜 |
| hosiery | h08 | 镂空短袜 |
| hosiery | h09 | 双色短袜 |
| hosiery | h10 | 渐变短袜 |
| hosiery | h11 | 竖纹短袜 |
| hosiery | h12 | 后跟蕾丝短袜 |
| hosiery | h13 | 开孔短袜 |
| hosiery | h14 | 卷边短袜 |
| hosiery | h15 | 缎面蝴蝶结短袜 |
| hosiery | h16 | 过膝蕾丝袜 |
| hosiery | h17 | 过膝缎带袜 |
| hosiery | h18 | 过膝网眼袜 |
| hosiery | h19 | 过膝竖纹袜 |
| hosiery | h20 | 过膝双色袜 |
| hosiery | h21 | 过膝渐变袜 |
| hosiery | h22 | 过膝开孔袜 |
| hosiery | h23 | 过膝珍珠袜 |
| hosiery | h24 | 过膝铃铛袜 |
| hosiery | h25 | 过膝荷叶边袜 |
| hosiery | h26 | 极薄透明袜 |
| hosiery | h27 | 银丝闪光袜 |
| hosiery | h28 | 脚踝蕾丝袜 |
| hosiery | h29 | 蕾丝腰头袜 |
| hosiery | h30 | 菱网连裤袜 |
| hosiery | h31 | 竖纹连裤袜 |
| hosiery | h32 | 渐变连裤袜 |
| hosiery | h33 | 后缝连裤袜 |
| hosiery | h34 | 开裆连裤袜 |
| hosiery | h35 | 双色连裤袜 |
| hosiery | h36 | 过膝缎带交叉袜 |
| hosiery | h37 | 过膝开裆连裤 |
| hosiery | h38 | 短袜小蝴蝶结 |
| hosiery | h39 | 过膝珍珠链袜 |
| hosiery | h40 | 连裤袜开叉纹 |
| hosiery | h41 | 短袜双色边 |
| hosiery | h42 | 过膝蕾丝开孔 |
| hosiery | h43 | 极薄黑丝 |
| hosiery | h44 | 短袜缎带垂 |
| hosiery | h45 | 过膝双色分界 |
| hosiery | h46 | 连裤袜蕾丝网 |
| him | m01 | 贞操锁·金属 |
| him | m02 | 贞操锁·硅胶 |
| him | m03 | 贞操锁·短款 |
| him | m04 | 尿道塞·男用 |
| him | m05 | 前列腺按摩器 |
| him | m06 | 电动前列腺 |
| him | m07 | 环形锁 |
| him | m08 | 束缚带·手腕 |
| him | m09 | 束缚带·脚踝 |
| him | m10 | 全身束缚网 |
| him | m11 | 项圈·男用 |
| him | m12 | 牵引绳 |
| him | m13 | 眼罩·男用 |
| him | m14 | 口塞·男用 |
| him | m15 | 夹·男用 |
| him | m16 | 电击环 |
| him | m17 | 皮带 |
| him | m18 | 束缚椅 |
| him | m19 | 吊环 |
| him | m20 | 延时环 |
| him | m21 | 吸盘固定器 |
| him | m22 | 灌肠器·男用 |
| him | m23 | 扩张塞 |

## 当前抽屉显示目录

用主清单构造 definitions，在内存执行 Avatar.catalog 和 TideUI 的名称、类别映射。共 52 个唯一命令，51 个不同显示名。“调整领口”同时出现于两个分组。此处不启动模型。

| 分组 | 显示名 | 命令依据 |
| --- | --- | --- |
| 舞蹈 | 万圣节舞蹈 | halloween |
| 舞蹈 | 无名小舞蹈 | wuming |
| 舞蹈 | 比心小舞蹈 | bixin |
| 舞蹈 | 左右摇 | sway |
| 舞蹈 | 律动 | beat |
| 角色表情 | 脸红 | 脸红 |
| 角色表情 | 爱心眼 | 爱心眼 |
| 角色表情 | 圈圈眼 | 圈圈眼 |
| 角色表情 | 得意眼神 | 屑屑眼 |
| 角色表情 | 眯眼笑 | ＞＜ |
| 角色表情 | 流泪 | 流泪 |
| 角色表情 | 流冷汗 | 流冷汗 |
| 角色表情 | 黑脸 | 黑脸 |
| 角色表情 | 兔牙 | 兔牙 |
| 角色表情 | 思考中 | 加载 |
| 角色表情 | 顶钢盆 | 钢盆 |
| 角色表情 | 黑框眼镜 | 黑框眼镜 |
| 角色表情 | 单片眼镜 | 单片眼镜 |
| 角色表情 | 竖起食指 | 竖食指开 |
| 角色表情 | 收起食指 | 竖食指关 |
| 角色表情 | 前倾 | 前倾 |
| 角色表情 | 切换尾巴 | 尾巴开关 |
| 角色表情 | 调整领口 | 胸口衣服 |
| 手势 | 举手 | Hand 0 |
| 手势 | 放下手 | Hand 1 |
| 手势 | 拿起狗尾草 | Hand 2 |
| 手势 | 收起狗尾草 | Hand 3 |
| 手势 | 伸出食指 | Hand 4 |
| 手势 | 收回食指 | Hand 5 |
| 情绪 | 开心 | Emotion 0 |
| 情绪 | 害羞 | Emotion 1 |
| 情绪 | 气鼓鼓 | Emotion 2 |
| 情绪 | 生气 | Emotion 3 |
| 情绪 | 惊讶 | Emotion 4 |
| 情绪 | 不知所措 | Emotion 5 |
| 情绪 | 心动 | Emotion 6 |
| 情绪 | 调皮 | Emotion 7 |
| 情绪 | 闹别扭 | Emotion 8 |
| 情绪 | 温柔 | Emotion 9 |
| 情绪 | 难过 | Emotion 10 |
| 情绪 | 尴尬 | Emotion 11 |
| 说话 | 狗尾草 | Talk 0 |
| 说话 | 抚胸 | Talk 1 |
| 说话 | 食指 | Talk 2 |
| 装扮动作 | 收起尾巴 | Outfit 5 |
| 装扮动作 | 调整领口 | Outfit 6 |
| 装扮动作 | 还原配饰 | Outfit 7 |
| 装扮动作 | 展开尾巴 | Outfit 10 |
| 装扮动作 | 还原领口 | Outfit 11 |
| 互动 | 摸头 | Tap 0 |
| 其他 | 挣脱 | Custom 0 |
| 待机 | 回到待机 | Idle 0 |
