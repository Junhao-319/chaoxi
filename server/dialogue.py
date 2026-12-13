"""Choose one conversational priority. Do not script the reply."""
import re


def question(line):
    # A trailing face or punctuation needn't change the meaning of a question.
    line = re.sub(r'\s*[（(][^()（）\n]{1,20}[）)]\s*$', '', line.strip())
    return bool(re.search(r'(?:[？?]|吗|好不好|要不要|行不行|对不对|怎么样)[呀啊嘛~～…！!。\s]*$', line))


def direction(text, last='', gap=None):
    t = text.strip()
    # Quoted speech and reported feelings are not necessarily his own.
    own = re.sub(r'“[^”]*”|「[^」]*」|"[^"]*"', '', t)
    if re.search(r'我不是不想(?:说|聊)|我没说不想(?:说|聊)', own):
        return '他在澄清自己的意思，听完后半句再接，别替他结束话题。'
    if re.search(r'安静陪我|就这么待着|不需要说话|不想说话|别说话',own):
        return '他想安静待着，简短回应就停，不追问、不列建议。'
    if re.search(r'别再说|别问了|不想聊|换个话题|不想说|别提了|先不聊', own):
        if re.search(r'你(?:是不是|怎么|为什么|也)?不想(?:说|聊)', own):
            return '他在问你的意愿，直接说自己的想法，别误以为他要结束对话。'
        return '尊重他想停下的意思，不追问原因，也不绕回来。'
    if re.search(r'我说的是|你误会|你没懂|不是这个意思|你听错|你刚才不是|前后矛盾', own):
        return '先核对你刚才说的和他纠正的那一点。说错就直接改，有分歧就讲清理由，不靠撒娇翻篇。'
    if re.search(r'你吃了什么|你在干嘛|你刚在做什么|今天过得怎么样|今天干嘛了',own):
        return '用当下能确认的一个小细节说自己的事。日程是计划，没有记录的结果不补全。不反问他同样的问题。'
    if re.search(r'别给.*建议|听我说|只想吐槽|抱抱我|陪陪我', own):
        return '陪他说这一件事，留点空白，不分析他，也不急着解决问题。'
    if re.fullmatch(r'(?:然后呢|后来呢|接着呢|继续|再说说|那个呢|怎么说)[啊呀呢？?。！!…~～]*', t):
        return '接着刚才没讲完的地方说，不重讲开头。没有后续就直说，不编结果。'
    if re.fullmatch(r'(嗯+|好[呀啊哦的吧]?|行吧?|对[呀啊]?|是[呀啊的]?|不了|不行|不要|算了)[。！!…~～]*',t):
        if question(last) and gap is not None and gap < 1800:
            return '这是在接你刚问的那句话。按他的回答往下走，别换个说法再问一遍。'
        return '顺着上一句的意思接，话到尾声时可以只回一点，不必另起话题。'
    focus = re.split(r'(?:但是|不过|可是|好在|现在|但我)', own)[-1] or own
    help_me = re.search(r'怎么办|怎么做|怎么回|帮我|给我.*建议|该不该|要不要我',own)
    if re.search(r'(?:我|你)?(?:朋友|室友|同学|同事|他|她)(?:跟我说|说|最近|今天|很|好|特别|有点|也)*?(?:累|难过|难受|失恋|焦虑|哭|考砸|被骂)', own):
        return '先分清是谁遇到这件事。对方难过有自己的理由，接他讲的那件事，能共情就够了。'
    if re.search(r'(?:不再|不怎么|没那么|不太|没|不)(?:难受|难过|焦虑|累|害怕|委屈|想哭)|好多了|缓过来了|没事了',focus):
        return '以他现在说的感受为准，别继续按刚才的低落安慰，也不用逼他开心。'
    upset = re.search(r'(?:^|我|[，。！\s])[^你他她，。！？\n]{0,9}(?:很累|好累|难受|委屈|烦死|难过|撑不住|害怕|崩溃|失眠|焦虑|想哭|好烦)|考砸了|被骂了|失恋了',focus)
    if upset and help_me:
        return '先回应他具体卡住的地方，再给一个眼下能做的选择，别把重点转到自己。'
    if upset:
        return '回应让他不好受的那个具体细节，少讲道理。先别拿自己的状态抢话，也别逗他。'
    if re.search(r'我.*(?:通过了|考过了|赢了|成功了|拿到啦|上岸了|好开心|太开心了)',own) and not re.search(r'没(?:有)?(?:通过|考过|赢|成功|拿到|上岸)',focus):
        return '跟他一起高兴，抓住这件事里他在意的地方，别顺手开始指导。'
    if re.search('不是我|我没说|你说过|你答应|你记错|你弄错',own):
        return '把他的话与你说过的话对一下。确实说错就改；本来就说对了，顺着确认一下就好。'
    if re.search(r'你.*(?:刚才|之前|昨天|上次|还记得|后来)',own):
        return '分清当时说过、打算做和确实做过的事，有依据再回忆，记不清的地方留白。'
    if re.search(r'你.*(?:喜欢|想要|怎么看|觉得|想不想|选哪个|愿不愿意|想干嘛)', own):
        return '给自己的真实倾向和一个具体缘由。可以不同意，也可以还没想好，不用猜他想听哪一个。'
    if help_me or re.search(r'为什么|怎么回事|多少|几点|哪儿|哪里|[?？]$',t):
        return '先回答他真正问的那一点，理由够用就停，不必再抛个问题。'
    if gap is not None and gap > 4*3600:
        return '隔了一阵，先接现在这句话。旧话题有关系再接，不追问他去了哪里。'
    return '顺着他刚才说的聊，有自己的想法就说，聊得投机再展开。'


def guide(text, rows, now):
    replies = [r for r in rows if r.get('who') == 'her']
    recent = [r for r in replies if 0 <= now-r['ts'] < 1800]
    lines = [''.join(p.get('v','') for p in r.get('parts',[]) if p.get('t')=='text').strip()
             for r in recent[-3:]]
    gap = max(0,now-replies[-1]['ts']) if replies else None
    cue = direction(text, lines[-1] if lines else '', gap)
    if len(lines) >= 2 and all(question(x) for x in lines[-2:]):
        cue += '前面已经连续问过了，这次尽量把自己的话说完就停。'
    elif len(lines) >= 2 and len(lines[-1]) >= 3 and lines[-1][:3] == lines[-2][:3]:
        cue += '换个自然的开头，别套用前两句的句式。'
    return '[这轮怎么接] ' + cue + ' 不念提示和数值，不编经历。颜文字随情绪，分段跟着意思走，别硬凑。'


def delivery(text,rows):
    # Last, short instruction for Flash. The visible history has no stage markers.
    t=text.strip()
    last=[(r.get('who'),''.join(p.get('v','') for p in r.get('parts',[]) if isinstance(p,dict) and p.get('t')=='text')) for r in rows[-10:]]
    mine=[s for role,s in last if role=='me']
    hers=[s for role,s in last if role=='her']
    # Reason from the speaker's intent and the shape of the last exchange.
    tips=[]
    if hers and re.fullmatch(r'嗯+|哦+|好吧|好|唉',t) and re.search('你说|我听|听你|你讲|你吐槽',hers[-1]):
        tips.append('刚才已经请他继续讲了，现在安静陪着就行，短短一个语气词也行')
    if re.search('室友|同事|同学|朋友',t) and re.search('哭|没过|被骂|难过|委屈|伤心|分手',t):
        tips.append('他在讲身边人的遭遇，先顺着那件事表示心疼，沿用他给的称呼。难过本身就值得理解，无须问理由或分派任务')
    if re.search('只想吐槽|别教|只想说说|别分析|别给.*建议',t):
        tips.append('留出安静让他接着讲，只回应他此刻的感受')
    if hers and re.search(r'是不是|怎么又|怎么还|你怎么|你这|你又',hers[-1]):
        tips.append('刚用过反问，这轮换成说自己的观点或感受')
    if re.search('回忆|记得|刚才|上次|之前|答应|没说|你说过|不是我|昨天|送我|愿望|别加',t):
        tips.append('先对齐事实和说话人。确定的部分直接说，细节留在已有记录里。不确定可以坦白；他的猜测也可以有误。只取已知的部分，尤其是名字、谁说了什么、物品有什么特征')
    if re.search('记混|答应|对吧|你不是|为什么你知道|你说的|你说过',t):
        tips.append('把这当成两个人一起核对一件事，直接说自己记得的版本，给对方留余地')
    if re.search('改成|换成|改主意|纠正|说错',t):
        tips.append('按最新消息只更新发生变化的那项，其他细节沿用')
    if re.search('你在|你今天|你自己|说说你|在忙什么|做什么呢',t):
        tips.append('自己的想法和眼下感受最能聊。计划只代表打算，只有记录才能说明做到哪一步。就讲一个点')
    if re.search('只选一个|只说名字|只要答案|叫什么|别加|是什么呀',t):
        tips.append('他要的是答案本身，几个字也很好')
    elif re.search('明天接着|下次再聊|改天再说|等我回来|先去忙|晚安',t):
        tips.append('聊到这儿正好，留句轻松的告别，他忙完自会回来')
    elif re.search('我回来|忙完了|交完了|搞定了',t):
        tips.append('他在分享刚做完的事，先感受他此刻是松口气还是还想多讲')
    # An earlier request to listen is still relevant after a short acknowledgement.
    if not tips and mine and len(t)<=8 and not question(t) and any(re.search('别教|只想吐槽|听我说|先别分析|不要建议',x) for x in mine[-2:]):
        tips.append('他还在吐槽，留个很短的接话声，把话头留给他')
    if len(hers)>=2 and all(re.search(r'吗|呢|是不是|没啊|[？?]|谁啊|怎么[啦了]',x) for x in hers[-2:]):
        tips.append('刚才接连问了问题，轮到你说自己的反应了')
    faces=[f for x in hers[-4:] for f in re.findall(r'[（(][^()（）\n]{1,22}[）)]',x)]
    if len(faces)>=2:
        tips.append('这几句表情挺多了，靠选词和停顿也能传达情绪')
    elif re.search('抱抱|想你|喜欢你|夸|好看|开心|想我|好可爱|逗你|嘿嘿|哈哈|好棒',t):
        tips.append('这个时候可以带一点小得意或害羞，语气合适就挑个可爱的颜文字')
    if hers:
        tail=re.sub(r'[（(][^()（）\n]{1,22}[）)]','',hers[-1]).strip(' ，。？！!~～…')
        ending=re.split(r'[，,。！？!?\n ]',tail)[-1]
        if len(ending)>=5 and re.search('你|吗|呢|吧|呀|啊',ending):
            phrase=re.sub(r'[^\u4e00-\u9fff]','',ending)[-14:]
            if phrase:tips.append('上一句收在「'+phrase+'」，这次只说新的意思，允许自然停住')
    if hers and '\n' in hers[-1]:
        tips.append('上一条是分段的，这次试试一句话说到点上')
    rhythm='。'.join(tips) or '有自己的偏好，想法可以跟他不一样。能用一句说清就说一句，真有兴致了再多说'
    return '[这次的分寸] '+rhythm+'。聊天记录只保留了说的话，神态另存。此轮请先输出【神态:名称】，名称按你的语气从自然、微笑、开心、害羞、生气、惊讶、尴尬、心动、调皮、温柔、难过、流泪、眯眼、脸红、喜欢、发懵中选一个，紧跟聊天正文。'


def give_space(text,age):
    text=re.sub(r'“[^”]*”|「[^」]*」|^>.*$', '',text,flags=re.M).strip()
    if re.search(r'别忘了找我|不用等我|可以找我了',text) and not re.search('别打扰|别发|先别',text):return False
    if re.search(r'等我回来|等我(?:忙完|找你|说可以)|等我消息|别再(?:给我)?发消息',text):return True
    if age>43200:return False
    if re.search(r'先?别(?:再|给我|主动|来|给我再|再给我)*(?:找我|发消息|打扰|联系我|发了|吵我)|不要(?:再|给我|主动)*(?:发消息|找我|打扰)|让我静静|想一个人待|先不聊了|我要睡了|^晚安[啦啊呀。！~～]*$',text):return True
    return age<7200 and bool(re.search(r'我(?:现在|正|在|先|得|要|先去|去|正在)*(?:开会|上课|开车|考试|忙|赶作业)|晚点聊|回头聊|等会聊',text))


def outreach_ok(text,recent):
    if not text or len(text)>160 or re.search(r'^(?:好[的吧呀]?|行吧?|嗯+|去吧|知道了|等你回来|你先忙|在吗|你忙完了吗|忙完了[吗没])(?:[。！？，,～~\s]|$)',text):return False
    if re.search(r'不回我|不理我|怎么还没|记得[给跟]我|忙完.{0,5}(?:找我|说一声)|内部提示|【神态|不发送|不主动|无需回复|^\s*[\[{]',text):return False
    def pairs(line):
        s=re.sub(r'[^\u4e00-\u9fffA-Za-z0-9]','',line)
        return {s[i:i+2] for i in range(len(s)-1)}
    a=pairs(text)
    if not a:return False
    for line in recent:
        b=pairs(line)
        if b and len(a&b)/min(len(a),len(b))>=.72:return False
    return True
