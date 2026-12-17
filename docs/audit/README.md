# 潮汐 · Ticket 0 审计索引

- [10 · Project Fatfish 0.4.9 功能对照、用户取舍与原生迁移目标](10-FATFISH-HANDOFF.md)

2026-12-13。已通读工作区 DESIGN_SPEC.md。本次只新增审计 Markdown。Ticket 1 已先行存在，本轮只复核，建议补验后再签收。

- [01 · 工程、存储与性能基线](01-stack.md)
- [02 · 路由、浮层与隐藏入口](02-navigation.md)
- [02A · 控件及隐藏行为索引](02a-controls.md)
- [03 · 服装、角色动作与表情](03-assets.md)
- [04 · 家园资产与修补台账](04-house.md)
- [05 · 帧率与两处遮挡的证据链](05-diagnostics.md)
- [06 · 规范冲突与后续清理顺序](06-conflicts.md)
- [07 · 已有 Ticket 1 只读复核](07-ticket1.md)

## 交接结论

- 当前家园为 Three.js r128。没有 Unity 工程，家具初评 S 0、A 5、B 26、C 2。高优先级为冰箱和厨房台体。独立装饰、门窗、庭院和角色另列。
- 主清单 38 动作、31 表情，按规则开放 31 和 18。加上三支视频舞蹈，共 52 个操作。日常套装 50 个，未核实目标五造型的模型绑定。
- 动作抽屉已移至主区。首用预览、请求丢失、首页活动优先级、穿搭与模型映射需要再验。历史帧率异常有候选算法，旧顶栏显示链未闭合。

## Git 检查点

应用仓库在工作区下的潮汐，分支 local/chaoxi-2.8.3，HEAD 6582d8e9829a2d38c8197ffee1417ab165aafb53。下表除规范外为审计前已有差异，末两项未跟踪。记录现有提交及文件摘要，未提交、打标签、暂存或重置。HEAD 不含这些工作树改动，哈希只能核验，无法恢复文件。

| 路径 | SHA-256 |
| --- | --- |
| ../DESIGN_SPEC.md | b31fbb77b3d1ee8f1de7891cf75296e7e57807cb4f8a9573b3acec05da5f7505 |
| desktop/Program.cs | 2435e79a78000b30b5986d8e9521ba9b1148823f736e9535424f87b93ecf7db8 |
| desktop/smoke.js | ffa1fe6b4580b260b065020ae678f6caed003fc51af681dbaf46b0a72860dbb5 |
| server/brain/server.py | bdd950951e4317dd8097a856f92f912865d6eabfe8bc511157e2c86615fc67dd |
| web/app.js | 7f1e47682ef34885a4ed454d41d3e343c6fe8e352e077b9d386a3d8f518f9a77 |
| web/companion.js | 26e6ea6754cbd6c3a8547c69eead7eb5559aff37b84aea9dd76e9c6121ae0175 |
| web/index.html | 53d2766d0a3066565333eb24f4ac665cffb146c932026a4cdb8035261de3a8d6 |
| web/live2d-stage.html | 1566417ff5be63a1c9a8f2c78eae197c4fa55a2167855d655892eff5763abd08 |
| web/stage-assets/avatar.mjs | c8513cd3fdc375810ddcd34220d224fc4ac200d066cf0c71f62c1ee6ef444e4e |
| web/tide-ui.css | b14d7f4c467132e8e923a69f0100907317e39044568933a8f13a3cb5ab73ff37 |
| web/tide-ui.js | 14a1779a3a9f4c167b339f47c3d93a3aa35e18d3872ff73737e5dfacedd01d72 |

范围为应用目录所有文件（含未跟踪和忽略项，排除 .git 及 docs/audit）与上层 DESIGN_SPEC.md。按相对路径排序，逐项拼接路径及原始字节的 SHA-256 基线为 448 ac699d38557eb8595e602ee4891d1efc7697005b516d6ac3d134565cdd3d13a2。

工作区根和应用仓库根分开，本次在两处 docs/audit 保留同一快照，后续以规范旁的工作区版为主。报告未包含密钥和聊天正文。未对外发布。
