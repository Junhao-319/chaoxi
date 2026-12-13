from pathlib import Path

p=Path('desktop/Program.cs')
s=p.read_text(encoding='utf-8-sig')
anchor='''                if (pure.StartsWith("/api/") || pure.StartsWith("/img/") || pure.StartsWith("/physio/"))
                    Proxy(ctx, raw);'''
assert anchor in s
s=s.replace(anchor,'''                if (pure == "/api/chat/tts" && ctx.Request.QueryString["v"] == "breeze-r03-v2")
                    LocalBreeze(ctx);
                else if (pure.StartsWith("/api/") || pure.StartsWith("/img/") || pure.StartsWith("/physio/"))
                    Proxy(ctx, raw);''')
marker='        private static void Proxy(HttpListenerContext ctx, string raw)'
assert marker in s
p.write_text(s.replace(marker,'''        private static void LocalBreeze(HttpListenerContext ctx)
        {
            string line = ctx.Request.QueryString["t"];
            if (ctx.Request.HttpMethod != "GET" || String.IsNullOrWhiteSpace(line) || line.Length > 180)
            {
                ctx.Response.StatusCode = 400;
                ctx.Response.Close();
                return;
            }
            try
            {
                string key = File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "breeze-link.key")).Trim();
                var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:18769/speak");
                req.Method = "POST";
                req.Timeout = req.ReadWriteTimeout = 47000;
                req.ContentType = "application/json";
                req.Headers["Authorization"] = "Bearer " + key;
                var payload = new StringBuilder("{\\\\\\"text\\\\\\":\\\\\\"");
                foreach (char c in line)
                    payload.Append("\\\\u").Append(((int)c).ToString("x4"));
                payload.Append("\\\\\\"}");
                byte[] data = Encoding.UTF8.GetBytes(payload.ToString());
                req.ContentLength = data.Length;
                using (var stream = req.GetRequestStream()) stream.Write(data, 0, data.Length);
                using (var upstream = req.GetResponse())
                using (var audio = upstream.GetResponseStream())
                using (var buffer = new MemoryStream())
                {
                    audio.CopyTo(buffer);
                    ctx.Response.Headers["Cache-Control"] = "no-store";
                    Write(ctx, 200, "audio/wav", buffer.ToArray(), "live");
                }
            }
            catch
            {
                ctx.Response.StatusCode = 503;
                ctx.Response.Close();
            }
        }

'''.replace('\\\\\\"','\\"')+marker).replace('2.5.17','2.5.18'),encoding='utf8')

p=Path('web/app.js')
s=p.read_text(encoding='utf-8-sig')
# Local desktop uses this when Breeze selected explicitly, or for a one-shot request.
s=s.replace('function chatSpeak(txt, btn) {','function chatSpeak(txt, btn, requestedVoice) {')
s=s.replace("var u = API + 'chat/tts?t=' + encodeURIComponent(txt.slice(0, 220));\n    if (chatVoice) u += '&v=' + encodeURIComponent(chatVoice);", """var voice = requestedVoice || chatVoice;
    if (location.port && voice === 'breeze-r03-v2' && (txt = txt.replace(/\\s*[（(][^()（）\\n]{1,18}[）)]\\s*$/, '')).length > 180) {
      var boundary = txt.slice(0, 180).search(/[。！？]/);
      txt = txt.slice(0, boundary >= 15 ? boundary+1 : 180);
    }
    var u = API + 'chat/tts?t=' + encodeURIComponent(txt.slice(0, 220));
    if (voice) u += '&v=' + encodeURIComponent(voice);""")
s=s.replace("if (pr && pr.catch) pr.catch(function () { chatSpeakStop(); });","""if (pr && pr.catch) pr.catch(function () {
      chatSpeakStop();
      if (voice === 'breeze-r03-v2') toast('小鱼丸语音暂不可用，请检查语音连接器');
    });""")
s=s.replace("        if (chatAuto) chatSpeak(d.reply || '');","""        var voiceRequested = /(?:^|[，。！？\\n])\\s*(?:请|可以|能不能)?(?:用语音|语音)(?:回(?:复|答)?我?|说)(?:一下|吧|呀)?(?=$|[\\s，。！？：!?:])/.test(text);
        if (voiceRequested && navigator.userAgent.includes('ChaoxiWindows')) {
          chatSpeak(d.reply || '', null, 'breeze-r03-v2');
        } else if (chatAuto) chatSpeak(d.reply || '');""")
s=s.replace("var chatVoice = '';", """if (navigator.userAgent.includes('ChaoxiWindows')) CHAT_VOICES.unshift(['breeze-r03-v2', '小鱼丸']);
var chatVoice = '';""")
p.write_text(s.replace('2.5.17','2.5.18'),encoding='utf8')
for name in ('web/index.html','web/stage-assets/studio.html','desktop/build.ps1','desktop/smoke.js'):
    p=Path(name)
    p.write_text(p.read_text(encoding='utf-8-sig').replace('2.5.17','2.5.18'),encoding='utf8')

