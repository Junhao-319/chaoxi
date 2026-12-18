# 潮汐 · 深海夜与暖金
以 web/design-tokens.css 为准。暖金标示当前位置，橘金用于主操作，海沫绿用于状态。暖色表面使用 ink-dark。
```css
--bg-deep:#0A1830;
--bg-panel:rgba(13,28,52,.68);
--bg-panel-solid:#10233F;
--bg-warm:#F6EBDD;
--panel-warm:rgba(255,248,238,.92);
--ink:#EAF0F8;
--ink-soft:rgba(234,240,248,.62);
--ink-dark:#2E2A26;
--accent:#E8A15C;
--accent-2:#E8C37A;
--seafoam:#7FB5A8;
--danger:#D96C5F;
--line:rgba(168,200,235,.16);
--line-warm:rgba(120,96,70,.18);
```
标题使用思源宋体或 Noto Serif SC 粗体，正文使用无衬线。字阶 12/13/15/20/28px，间距 4/8/16/24/40px，圆角 10/16/24px。胶囊圆角为高度的一半。
动效 120/220/420ms，仅改变 transform 和 opacity。导航弹簧刚度 400，阻尼 32，质量 0.9。减少动态效果时直接定位。
流畅、均衡、极致分别允许 0/30/60 个拖尾粒子和 0/1/2 层背景模糊。保留场景美术和用户的静音、拖尾偏好。
