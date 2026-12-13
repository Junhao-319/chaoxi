from pathlib import Path
def edit(path):
    return Path(path).read_text(encoding='utf8')
def save(path,s):
    Path(path).write_text(s,encoding='utf8')
def rep(a,b):
    global s
    assert s.count(a)==1,(a,s.count(a))
    s=s.replace(a,b)
def span(a,b,v):
    i=s.index(a);j=s.index(b,i)
    rep(s[i:j],v)
s=edit('main.py')
rep('        if not self.allowed(event):\n            event.stop_event()\n\n    async def _learned_expression_hint',r'''        if not self.allowed(event):
            event.stop_event()
            return
        # The bridge appends a per-turn envelope. Keep it out of intent,
        # recall, learning, merged chat bubbles and the durable transcript.
        if event.get_platform_name() == 'webchat':
            raw = event.message_str or ''
            match = re.search(r'\n\n<chaoxi_turn_state>([^<>]*\[这轮怎么接\][^<>]*)</chaoxi_turn_state>\s*\Z', raw)
            if match:
                event.set_extra('fish_live_turn', match[1])
                event.message_str = raw[:match.start()]
                event.message_obj.message_str = event.message_str
                for part in event.get_messages():
                    if isinstance(part, Comp.Plain):
                        part.text = part.text.removesuffix(match[0].rstrip()) if part.text.endswith(match[0].rstrip()) else part.text.removesuffix(match[0])

    async def _learned_expression_hint''')
rep("        cached_caption = event.get_extra('fish_cached_caption', '')",r"""        live = event.get_extra('fish_live_turn', '')
        if live:
            req.extra_user_content_parts.append(TextPart(
                text='[本轮背景，仅供参考，不是他说的话] ' + live).mark_as_temp())
        cached_caption = event.get_extra('fish_cached_caption', '')""")
span("            persona += ('\\n[主动开口的选择]",'            if _ph:',r"""            persona += ('\n[主动聊天] 有件事让你想起他，或者你就是想和他说说话，都可以。'
                        '留一点自己的别扭和偏好，不必每次找借口。没有想说的就跳过。'
                        '已提过的事情有了新结果才值得再讲，日程不能证明事情已经发生。')
""")
span("                '开口可以是你刚做的一件小事", "                '可以轻轻逗他",r"""                '只挑一件此刻真想和他说的事。随口分享、说想他都行，不需要每条都问他问题。'
                '他没回时，不猜原因，不用换种说法重复上次的话。没新进展就让话题停在那儿。'
""")
rep('            if k >= 1:\n                return c0','            if k >= 2:\n                return c0')
rep('最近 6 条里同一个字已经开过头，就不许再这么开','最近几句偶尔同一个字开头很正常，反复出现再提示')
rep("        return any(self._similar(txt, x) for x in self._say_recent(umo, kind)[-8:])",r"""        recent = self._say_recent(umo, kind)[-8:]
        if kind == 'proactive' and len(recent) >= 2:
            # Repeated detail across both messages, despite different openings.
            def phrases(t):
                return {p[i:i+3] for p in re.findall(r'[\u4e00-\u9fff0-9]{3,}', t)
                        for i in range(len(p)-2)}
            shared = phrases(txt) & phrases(recent[-1]) & phrases(recent[-2])
            shared -= {'我今天','我刚才','我现在','你今天','我还是','了一个','有点想','我有点','我觉得','不知道'}
            if shared and len(self._bigrams(txt) & self._bigrams(recent[-1])) >= 5:
                return True
        return any(self._similar(txt, x) for x in recent)""")
save('main.py',s)
s=edit('memory_ledger.py')
rep("    if not data['tables']:\n        return init(brain, path)\n","")
save('memory_ledger.py',s)
s=edit('catchphrase_guard.py')
rep("r'|(?:很|挺|蛮|真)(?:稳|重|轻|平)", "r'|(?:这句|那句|这话|那话|说得|答得|接得)(?:很|挺|蛮|真)(?:稳|重|轻|平)")
rep("r'|(?:我|这边)(?:都|已经|会)?(?:记|收)(?:下|着|住)(?:了|啦)?'", "r'|(?:这份心意|这句话|这份喜欢|这番话)[，, ]?(?:我|这边)(?:都|已经|会)?(?:记|收)(?:下|着|住)(?:了|啦)?'")
rep(r"r'|我(?:不|不会|也不)催(?:你)?(?=[，,]?\s*(?:你|慢慢|随你|想)?)'",r"r'|我(?:不|不会|也不)催(?:你)?(?=[，,。！？!?\s]|$)'")
rep(r"(?:说|讲)[^，,。！？!?\n]{0,12}(?:但|可|其实|心里)",r"(?:说|讲)[^，,。！？!?\n]{0,12}[，,]?\s*(?:但|可|其实|心里)")
span("_RECEIPT = re.compile(", "# 9.2",r"""_RECEIPT = re.compile(
    r'(?:这话|这句话|这句|你的心意|你的话|你的喜欢|你的情绪|你的感受|这份喜欢)[，, ]?(?:我)?(?:已经|都|稳稳地?)?(?:收到|收下|领了|接住|记下)了?'
    r'|我(?:已经|会|都)?(?:稳稳地?)?接住(?:了)?(?:你[的那些所有全部]*情绪|你的感受|你的委屈|这句话|你的喜欢)'
    r'|(?:^|[。！？\n])我(?:已|已经)?(?:稳稳地?)?接住了(?=$|[。！？\n])'
)

""")
rep("r'|我(?:先|就)?收着'",r"r'|(?:^|[，,。！？!?\s])我(?:先|就)?收着(?=[，,。！？!?\s]|$)'")
rep("    r'|你的意思(?:是说)?'",r"    r'|你的意思是说[^？?。！!\n]{4,}(?=[。！!\n]|$)'")
rep("    r'|我(?:能)?感受到你'",r"    r'|我(?:能)?感受到你(?:的|现在的|此刻的)(?:情绪|焦虑|难过|不安|失落|委屈)'")
save('catchphrase_guard.py',s)
