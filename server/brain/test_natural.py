import ast, asyncio, re, sqlite3, tempfile, unittest
from pathlib import Path
from types import SimpleNamespace as NS
import catchphrase_guard as guard
import memory_ledger as ledger

class Plain:
    def __init__(self,text):self.text=text
Comp=NS(Plain=Plain)
tree=ast.parse(Path(__file__).with_name('main.py').read_text(encoding='utf8'))
body=next(x.body for x in tree.body if isinstance(x,ast.ClassDef) and x.name=='FishGirlBrain')
methods={}
for f in body:
    if getattr(f,'name','') in ('private_owner_only','_say_hit','_similar','_bigrams','_same_opening'):
        if f.name=='private_owner_only':
            f.decorator_list=[]
            f.args.args[-1].annotation=None
        exec(compile(ast.Module([f],type_ignores=[]),'main.py','exec'),globals(),methods)
Brain=type('Brain',(),methods)
class Natural(unittest.TestCase):
    def test_ordinary(self):
        for t in ('我接住了球','快递我收到了','我记住了','我收拾一下桌子','这条裙子我收着了','书包很重','桌子挺稳','这张纸很轻','我不会催你交作业','我在，慢慢说','我不催你，慢慢来','你的意思是说周末去吗？','你不是一个人去的吗？','我领你去食堂','你现在需要的是哪本书？','我先听你说 (｡･ω･｡)'):
            with self.subTest(t=t):
                self.assertFalse(guard.catchphrase_issues(t))
                self.assertEqual(guard.strip_catchphrase(t),t)
    def test_cliches(self):
        for t in ('这句话我收下了','我接住了','稳稳接住你的情绪','你的情绪我接住了','你嘴上说不想去，其实还是想去','这句话说得挺稳','我理解你的感受','希望能帮到你','从你的描述我听出你很焦虑'):
            with self.subTest(t=t):self.assertTrue(guard.catchphrase_issues(t))
    def test_bridge(self):
        b=Brain();b.allowed=lambda e: True
        for platform in ['webchat','qq']:
            extra={}
            raw='我今天好累\n\n<chaoxi_turn_state>午饭计划[这轮怎么接]陪他说话</chaoxi_turn_state>'
            p=Plain(raw)
            evt=NS(message_str=raw,message_obj=NS(),get_platform_name=lambda:platform,
                   get_messages=lambda:[p],set_extra=extra.__setitem__)
            asyncio.run(b.private_owner_only(evt))
            self.assertEqual(evt.message_str,'我今天好累' if platform=='webchat' else raw)
            self.assertEqual(p.text,evt.message_str)
            self.assertEqual(bool(extra), platform=='webchat')
    def test_repeat(self):
        b=Brain()
        b._say_recent=lambda *_:['今天早八迟到两分钟，老师点完名了','那个…早上迟到那两分钟，到底记不记旷课啊，我还没敢问老师']
        self.assertTrue(b._say_hit('x','proactive','那两分钟我还是没敢去问老师，就搁那儿悬着。下午没课，打了几局游戏'))
        self.assertFalse(b._say_hit('x','proactive','问过了，老师说没事，白担心一上午'))
    def test_ledger(self):
        with tempfile.TemporaryDirectory() as tmp:
            conn=sqlite3.connect(':memory:')
            conn.executescript("create table memories(id,text);insert into memories values(1,'test');create table summaries(id,text);create table events(id,title,detail)")
            brain=NS(db=conn)
            for count in (1,0):
                added,stats=ledger.sync(brain,str(Path(tmp)/'test.json'))
                self.assertEqual(added,count)
                self.assertEqual(stats['memories']['total'],1)
            conn.close()
if __name__=='__main__':unittest.main()
