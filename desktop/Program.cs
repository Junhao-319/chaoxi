using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Speech.Recognition;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly: AssemblyVersion("2.8.5.0")]
[assembly: AssemblyFileVersion("2.8.5.0")]

namespace Cabinet
{
    // 入口类刻意不引用 WebView2 类型：
    // 先把程序集解析器挂上，再去 Boot 里碰 WebView2。
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolveManaged;
            Boot.Run();
        }

        private static Assembly ResolveManaged(object sender, ResolveEventArgs args)
        {
            try
            {
                string simple = new AssemblyName(args.Name).Name;
                Assembly self = Assembly.GetExecutingAssembly();
                Stream s = self.GetManifestResourceStream(simple + ".dll");
                if (s == null) return null;
                byte[] buf = new byte[s.Length];
                int off = 0;
                while (off < buf.Length)
                {
                    int n = s.Read(buf, off, buf.Length - off);
                    if (n <= 0) break;
                    off += n;
                }
                return Assembly.Load(buf);
            }
            catch (Exception) { return null; }
        }
    }

    internal static class Boot
    {
#if CHAOXI_SMOKE
        public const int PORT = 8869;
#else
        public const int PORT = 8862;
#endif
        public const string REMOTE = "http://47.117.79.159/a/ed1d4aa0dd2/";
        public static bool LocalOk;
        public static string CacheRoot
        {
            get
            {
                return Directory.Exists(@"E:\")
                    ? @"E:\Chaoxi\Cache"
                    : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Chaoxi", "Cache");
            }
        }

        public static void Run()
        {
            ServicePointManager.DefaultConnectionLimit = 12;
            Native.ExtractLoader();
            try { LocalOk = LocalServer.Start(PORT); }
            catch (Exception) { LocalOk = false; }
#if !CHAOXI_SMOKE
            System.Threading.Tasks.Task.Run((Action)LocalServer.EnsureBreezeStarted);
#endif
            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
            }
            catch (Exception) { }
            Application.Run(new MainForm());
        }
    }

    internal static class Native
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string path);

        public static void ExtractLoader()
        {
            try
            {
                string dir = Path.Combine(Path.GetTempPath(), "CabinetWV2");
                Directory.CreateDirectory(dir);
                string dll = Path.Combine(dir, "WebView2Loader.dll");
                Assembly self = Assembly.GetExecutingAssembly();
                Stream s = self.GetManifestResourceStream("WebView2Loader.dll");
                if (s != null)
                {
                    long want = s.Length;
                    bool need = true;
                    if (File.Exists(dll))
                    {
                        try { need = new FileInfo(dll).Length != want; }
                        catch (Exception) { need = true; }
                    }
                    if (need)
                    {
                        using (FileStream f = new FileStream(dll, FileMode.Create, FileAccess.Write))
                        {
                            byte[] buf = new byte[16384];
                            int n;
                            while ((n = s.Read(buf, 0, buf.Length)) > 0) f.Write(buf, 0, n);
                        }
                    }
                }
                LoadLibrary(dll);
            }
            catch (Exception) { }
        }
    }

    /// <summary>
    /// 本地服务：前端从 exe 里读，数据走远程，抓到的存磁盘。
    /// 断网时页面照样打得开，看到的是上一次的数据。
    /// </summary>
    internal static class LocalServer
    {
        private static readonly string VendorTag = "\"" + Assembly.GetExecutingAssembly().ManifestModule.ModuleVersionId.ToString("N") + "\"";
        private static string _cache = "";
        // 必须是字段：局部变量交给线程后没人持有，GC 一收监听就断了，
        // 表现是「本地服务过了几分钟突然连不上」。
        private static HttpListener _listener;

        public static string CacheDir
        {
            get
            {
                if (_cache.Length == 0)
                {
                    _cache = Path.Combine(Boot.CacheRoot, "data");
                    Directory.CreateDirectory(_cache);
                }
                return _cache;
            }
        }

        private static string Key(string path)
        {
            var sb = new StringBuilder();
            foreach (char c in path)
            {
                if (char.IsLetterOrDigit(c) || c == '.' || c == '_' || c == '-') sb.Append(c);
                else sb.Append('_');
            }
            return Path.Combine(CacheDir, sb.ToString());
        }

        private static void Save(string path, byte[] data)
        {
            try { File.WriteAllBytes(Key(path), data); } catch (Exception) { }
        }

        private static byte[] Load(string path)
        {
            try
            {
                string f = Key(path);
                if (File.Exists(f)) return File.ReadAllBytes(f);
            }
            catch (Exception) { }
            return null;
        }

        public static bool Start(int port)
        {
            try
            {
                _listener = new HttpListener();
                _listener.Prefixes.Add("http://127.0.0.1:" + port + "/");
                _listener.Start();
                var t = new Thread(Loop);
                t.IsBackground = true;
                t.Start(_listener);
                return true;
            }
            catch (Exception)
            {
                if (_listener != null) _listener.Close();
                _listener = null;
                return false;
            }
        }

        private static void Loop(object state)
        {
            var l = (HttpListener)state;
            while (true)
            {
                try
                {
                    HttpListenerContext ctx = l.GetContext();
                    ThreadPool.QueueUserWorkItem(delegate (object c) { Handle((HttpListenerContext)c); }, ctx);
                }
                catch (HttpListenerException)
                {
                    // 监听被关掉了才退出
                    if (!l.IsListening) return;
                    Thread.Sleep(20);
                }
                catch (ObjectDisposedException) { return; }
                catch (Exception) { Thread.Sleep(20); }
            }
        }

        private static void Handle(HttpListenerContext ctx)
        {
            try
            {
                string raw = ctx.Request.RawUrl ?? "/";
                string pure = ctx.Request.Url.AbsolutePath;
                if (pure == "/api/chat/tts" && ctx.Request.QueryString["v"] == "breeze-r03-v2")
                    LocalBreeze(ctx);
                else if (pure.StartsWith("/api/") || pure.StartsWith("/img/") || pure.StartsWith("/physio/"))
                    Proxy(ctx, raw);
                else
                    StaticFile(ctx, pure);
            }
            catch (Exception)
            {
                try { ctx.Response.StatusCode = 500; ctx.Response.Close(); } catch (Exception) { }
            }
        }

        private static bool PortOpen(int port)
        {
            try
            {
                using (var c = new System.Net.Sockets.TcpClient())
                {
                    var ar = c.BeginConnect("127.0.0.1", port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(220)) return false;
                    c.EndConnect(ar);
                    return true;
                }
            }
            catch { return false; }
        }

        public static void EnsureBreezeStarted()
        {
            try
            {
                string root = @"E:\qianxia_voice\breeze_tts";
                string binDir = Path.Combine(root, @"bin\breeze-tts-2-v0.1.7-windows-x64-vulkan");
                string serverExe = Path.Combine(binDir, "breeze-server.exe");
                string model = Path.Combine(root, @"models\breeze-tts-2-q8_0.gguf");
                string hubPy = Path.Combine(root, "breeze_astrbot_hub.py");
                if (!PortOpen(8137) && File.Exists(serverExe) && File.Exists(model))
                {
                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = serverExe,
                        Arguments = "\"" + model + "\" --host 127.0.0.1 --port 8137 --webui",
                        WorkingDirectory = binDir,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
                    };
                    System.Diagnostics.Process.Start(psi);
                }
                if (!PortOpen(18765) && !PortOpen(18769) && File.Exists(hubPy))
                {
                    string py = File.Exists(@"D:\python\python.exe") ? @"D:\python\python.exe" : "python.exe";
                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = py,
                        Arguments = "\"" + hubPy + "\"",
                        WorkingDirectory = root,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
                    };
                    System.Diagnostics.Process.Start(psi);
                }
            }
            catch { }
        }

        private static string EscapeJson(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s) sb.Append("\\u").Append(((int)c).ToString("x4"));
            return sb.ToString();
        }

        private static void LocalBreeze(HttpListenerContext ctx)
        {
            string line = ctx.Request.QueryString["t"];
            if (ctx.Request.HttpMethod != "GET" || String.IsNullOrWhiteSpace(line) || line.Length > 180)
            {
                ctx.Response.StatusCode = 400;
                ctx.Response.Close();
                return;
            }
            string mood = ctx.Request.QueryString["mood"];
            if (mood != "shy" && mood != "playful" && mood != "bright" && mood != "soft") mood = "natural";
            string keyPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "breeze-link.key");
            if (File.Exists(keyPath) && PortOpen(18769))
            {
                try
                {
                    string key = File.ReadAllText(keyPath).Trim();
                    var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:18769/speak");
                    req.Method = "POST";
                    req.Timeout = req.ReadWriteTimeout = 47000;
                    req.Proxy = null;
                    req.ServicePoint.Expect100Continue = false;
                    if (ctx.Request.QueryString["stream"] == "pcm16") req.Headers["X-Tide-Stream"] = "pcm16";
                    req.ContentType = "application/json";
                    req.Headers["Authorization"] = "Bearer " + key;
                    byte[] data = Encoding.UTF8.GetBytes("{\"text\":\"" + EscapeJson(line) + "\",\"mood\":\"" + mood + "\"}");
                    req.ContentLength = data.Length;
                    using (var stream = req.GetRequestStream()) stream.Write(data, 0, data.Length);
                    using (var upstream = req.GetResponse())
                    using (var audio = upstream.GetResponseStream())
                    using (var buffer = new MemoryStream())
                    {
                        ctx.Response.Headers["Cache-Control"] = "no-store";
                        int hz;
                        if (Int32.TryParse(upstream.Headers["X-Tide-PCM"], out hz) && hz >= 8000 && hz <= 96000)
                        {
                            ctx.Response.ContentType = "application/octet-stream";
                            ctx.Response.Headers["X-Tide-PCM"] = hz.ToString();
                            ctx.Response.SendChunked = true;
                            byte[] chunk = new byte[4096];
                            try
                            {
                                int count;
                                while ((count = audio.Read(chunk, 0, chunk.Length)) > 0)
                                {
                                    ctx.Response.OutputStream.Write(chunk, 0, count);
                                    ctx.Response.OutputStream.Flush();
                                }
                                ctx.Response.Close();
                            }
                            catch { ctx.Response.Abort(); }
                            return;
                        }
                        audio.CopyTo(buffer);
                        Write(ctx, 200, "audio/wav", buffer.ToArray(), "live");
                        return;
                    }
                }
                catch { }
            }
            // Seamless direct fallback to local Breeze TTS 2 hub (127.0.0.1:18765)
            try
            {
                string style = mood == "natural" ? "auto" : mood;
                var req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:18765/speak");
                req.Method = "POST";
                req.Timeout = req.ReadWriteTimeout = 60000;
                req.Proxy = null;
                req.ServicePoint.Expect100Continue = false;
                req.ContentType = "application/json";
                byte[] data = Encoding.UTF8.GetBytes("{\"text\":\"" + EscapeJson(line) + "\",\"style\":\"" + style + "\"}");
                req.ContentLength = data.Length;
                using (var stream = req.GetRequestStream()) stream.Write(data, 0, data.Length);
                using (var upstream = req.GetResponse())
                using (var audio = upstream.GetResponseStream())
                using (var buffer = new MemoryStream())
                {
                    ctx.Response.Headers["Cache-Control"] = "no-store";
                    audio.CopyTo(buffer);
                    Write(ctx, 200, "audio/wav", buffer.ToArray(), "live");
                }
            }
            catch
            {
                ctx.Response.StatusCode = 503;
                ctx.Response.Close();
            }
        }

        private static void Proxy(HttpListenerContext ctx, string raw)
        {
#if CHAOXI_SMOKE
            if (ctx.Request.HttpMethod != "GET" && ctx.Request.HttpMethod != "HEAD")
            {
                ctx.Response.StatusCode = 405;
                ctx.Response.Close();
                return;
            }
#endif
            byte[] body = new byte[0];
            try
            {
                if (ctx.Request.HasEntityBody)
                {
                    using (var ms = new MemoryStream())
                    {
                        ctx.Request.InputStream.CopyTo(ms);
                        body = ms.ToArray();
                    }
                }
            }
            catch (Exception) { }

            string method = ctx.Request.HttpMethod;
            try
            {
                bool isChat = raw.StartsWith("/api/chat");
                bool isPanel = raw.StartsWith("/physio/");
                bool isModel = method == "GET" && raw.StartsWith("/physio/model/");
                var wr = (HttpWebRequest)WebRequest.Create(Boot.REMOTE + raw.TrimStart('/'));
                wr.Method = method;
                wr.Timeout = isChat ? 180000 : (isPanel ? 60000 : 6000);
                wr.ReadWriteTimeout = isChat ? 180000 : (isPanel ? 60000 : 6000);
                wr.UserAgent = "CabinetApp/1.0";
                if (body.Length > 0)
                {
                    if (!string.IsNullOrEmpty(ctx.Request.ContentType))
                        wr.ContentType = ctx.Request.ContentType;
                    wr.ContentLength = body.Length;
                    using (Stream s = wr.GetRequestStream()) s.Write(body, 0, body.Length);
                }
                using (var resp = (HttpWebResponse)wr.GetResponse())
                using (Stream rs = resp.GetResponseStream())
                {
                    if (raw.StartsWith("/api/chat/stream") || isModel)
                    {
                        ctx.Response.StatusCode = (int)resp.StatusCode;
                        ctx.Response.ContentType = resp.ContentType;
                        ctx.Response.Headers["Cache-Control"] = "no-store";
                        ctx.Response.SendChunked = true;
                        try
                        {
                            var buffer = new byte[8192];
                            int count;
                            while ((count = rs.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                ctx.Response.OutputStream.Write(buffer, 0, count);
                                ctx.Response.OutputStream.Flush();
                            }
                        }
                        finally { ctx.Response.Close(); }
                        return;
                    }
                    var ms = new MemoryStream();
                    rs.CopyTo(ms);
                    byte[] data = ms.ToArray();
                    if ((int)resp.StatusCode == 200 && method == "GET" && raw.StartsWith("/api/"))
                        Save(raw, data);
                    Write(ctx, (int)resp.StatusCode, resp.ContentType, data, "live");
                }
            }
            catch (Exception)
            {
                byte[] cached = method == "GET" ? Load(raw) : null;
                if (cached != null)
                    Write(ctx, 200, GuessType(raw), cached, "cache");
                else
                    Write(ctx, 503, "application/json; charset=utf-8",
                          Encoding.UTF8.GetBytes("{\"offline\":true}"), "none");
            }
        }

        private static void StaticFile(HttpListenerContext ctx, string pure)
        {
            string name = pure == null ? "" : Uri.UnescapeDataString(pure.Trim('/'));
            if (name.Length == 0) name = "index.html";
            if (name.IndexOf("..") >= 0)
            {
                Write(ctx, 404, "text/plain", Encoding.UTF8.GetBytes("404"), "");
                return;
            }
            string res = "web." + name.Replace('/', '.');
            Assembly self = Assembly.GetExecutingAssembly();
            Stream st = null;
            try { st = self.GetManifestResourceStream(res); }
            catch (Exception) { }
            if (st == null)
            {
                Write(ctx, 404, "text/plain; charset=utf-8",
                      Encoding.UTF8.GetBytes("404"), "");
                return;
            }
            using (st)
            {
                var response = ctx.Response;
                response.ContentType = Mime(name);
                bool media = name.EndsWith(".webm", StringComparison.OrdinalIgnoreCase);
                bool vendor = name.StartsWith("stage-assets/original/vendor/")
                    || (name.StartsWith("house/official/static/") && name.EndsWith(".js"));
                response.Headers["Cache-Control"] = vendor ? "no-cache" :
                    ((name.StartsWith("stage-assets/model/") && !name.EndsWith(".json"))
                    || name.StartsWith("house/official/static/models/")
                    ? "public, max-age=86400" : "no-store");
                if (vendor)
                {
                    response.Headers["ETag"] = VendorTag;
                    if (ctx.Request.Headers["If-None-Match"] == VendorTag)
                    {
                        response.StatusCode = 304;
                        response.Close();
                        return;
                    }
                }
                long start = 0;
                long end = st.Length - 1;
                string range = media ? ctx.Request.Headers["Range"] : null;
                if (media) response.Headers["Accept-Ranges"] = "bytes";
                if (!string.IsNullOrEmpty(range) && range.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase))
                {
                    string[] parts = range.Substring(6).Split('-');
                    long parsed;
                    if (parts.Length == 2 && parts[0].Length == 0 && long.TryParse(parts[1], out parsed) && parsed > 0)
                        start = Math.Max(0, st.Length - parsed);
                    else if (parts.Length == 2 && long.TryParse(parts[0], out parsed) && parsed >= 0)
                    {
                        start = parsed;
                        if (parts[1].Length > 0 && long.TryParse(parts[1], out parsed)) end = Math.Min(end, parsed);
                    }
                    else start = st.Length;
                    if (start > end || start >= st.Length)
                    {
                        response.StatusCode = 416;
                        response.Headers["Content-Range"] = "bytes */" + st.Length;
                        response.Close();
                        return;
                    }
                    response.StatusCode = 206;
                    response.Headers["Content-Range"] = string.Format("bytes {0}-{1}/{2}", start, end, st.Length);
                }
                long remaining = end - start + 1;
                response.ContentLength64 = remaining;
                if (ctx.Request.HttpMethod != "HEAD")
                {
                    st.Seek(start, SeekOrigin.Begin);
                    var buffer = new byte[65536];
                    while (remaining > 0)
                    {
                        int n = st.Read(buffer, 0, (int)Math.Min(remaining, buffer.Length));
                        if (n == 0) break;
                        response.OutputStream.Write(buffer, 0, n);
                        remaining -= n;
                    }
                }
                response.Close();
            }
        }

        private static string GuessType(string path)
        {
            string p = path.ToLower();
            if (p.IndexOf(".mjs") >= 0 || p.IndexOf(".js") >= 0) return "text/javascript; charset=utf-8";
            if (p.IndexOf(".css") >= 0) return "text/css; charset=utf-8";
            if (p.IndexOf(".png") >= 0) return "image/png";
            if (p.IndexOf(".jpg") >= 0 || p.IndexOf(".jpeg") >= 0) return "image/jpeg";
            if (p.IndexOf(".webp") >= 0) return "image/webp";
            if (p.IndexOf("physio/") >= 0 && p.IndexOf(".html") < 0) return "application/octet-stream";
            return "application/json; charset=utf-8";
        }

        private static string Mime(string name)
        {
            string p = name.ToLower();
            if (p.EndsWith(".html")) return "text/html; charset=utf-8";
            if (p.EndsWith(".css")) return "text/css; charset=utf-8";
            if (p.EndsWith(".js") || p.EndsWith(".mjs")) return "text/javascript; charset=utf-8";
            if (p.EndsWith(".json")) return "application/json; charset=utf-8";
            if (p.EndsWith(".webmanifest")) return "application/manifest+json; charset=utf-8";
            if (p.EndsWith(".png")) return "image/png";
            if (p.EndsWith(".jpg") || p.EndsWith(".jpeg")) return "image/jpeg";
            if (p.EndsWith(".webp")) return "image/webp";
            if (p.EndsWith(".svg")) return "image/svg+xml";
            if (p.EndsWith(".webm")) return "video/webm";
            if (p.EndsWith(".wav")) return "audio/wav";
            if (p.EndsWith(".mp3")) return "audio/mpeg";
            if (p.EndsWith(".gltf")) return "model/gltf+json; charset=utf-8";
            if (p.EndsWith(".glb")) return "model/gltf-binary";
            return "application/octet-stream";
        }

        private static void Write(HttpListenerContext ctx, int code, string type, byte[] data, string src)
        {
            try
            {
                ctx.Response.StatusCode = code;
                if (!string.IsNullOrEmpty(type)) ctx.Response.ContentType = type;
                ctx.Response.Headers["Cache-Control"] = "no-store";
                if (src.Length > 0) ctx.Response.Headers["X-Source"] = src;
                ctx.Response.ContentLength64 = data.Length;
                ctx.Response.OutputStream.Write(data, 0, data.Length);
                ctx.Response.OutputStream.Close();
            }
            catch (Exception) { }
        }
    }

    public class MainForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
        [StructLayout(LayoutKind.Sequential)]
        private struct MARGINS { public int Left, Right, Top, Bottom; }
        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr window, ref MARGINS margins);
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int left, top, right, bottom; }
        [StructLayout(LayoutKind.Sequential)]
        private struct NCCALCSIZE_PARAMS { public RECT r0, r1, r2; public IntPtr lppos; }

        private readonly System.Diagnostics.Stopwatch dragClock = new System.Diagnostics.Stopwatch();
        private Point dragPoint;
        private bool movingWindow;
        private double dragDistance, dragPeak;

        private void SampleDrag(bool finished)
        {
            if (!dragClock.IsRunning) return;
            long elapsed = dragClock.ElapsedMilliseconds;
            if (!finished && elapsed < 16) return;
            Point pt = Cursor.Position;
            int dx = pt.X - dragPoint.X, dy = pt.Y - dragPoint.Y;
            dragPoint = pt;
            if (finished) dragClock.Stop(); else dragClock.Restart();
            double distance = Math.Sqrt((double)dx * dx + (double)dy * dy);
            double rate = 1000.0 / Math.Max(16L, elapsed);
            dragDistance += distance;
            dragPeak = Math.Max(dragPeak, distance * rate);
            try
            {
                if (web == null || web.IsDisposed || web.CoreWebView2 == null) return;
                if (distance > 0)
                    web.CoreWebView2.PostWebMessageAsString("move:" + (int)(dx * rate) + ":" + (int)(dy * rate));
                if (finished && dragDistance > 0)
                    web.CoreWebView2.PostWebMessageAsString(dragDistance >= 420 && dragPeak >= 950 ? "move:large" : "move:end");
            }
            catch (InvalidOperationException) { }
            catch (COMException) { }
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_ENTERSIZEMOVE = 0x0231, WM_MOVING = 0x0216, WM_EXITSIZEMOVE = 0x0232;
            if (m.Msg == WM_ENTERSIZEMOVE)
            {
                movingWindow = false;
                dragPoint = Cursor.Position;
                dragDistance = dragPeak = 0;
                dragClock.Restart();
            }
            else if (m.Msg == WM_MOVING) { movingWindow = true; SampleDrag(false); }
            else if (m.Msg == WM_EXITSIZEMOVE)
            {
                if (movingWindow) { SampleDrag(true); movingWindow = false; }
                else dragClock.Stop();
            }
            const int WM_NCCALCSIZE = 0x0083;
            const int WM_NCHITTEST = 0x0084;
            if (m.Msg == WM_NCCALCSIZE && m.WParam != IntPtr.Zero)
            {
                if (WindowState == FormWindowState.Maximized)
                {
                    var p = (NCCALCSIZE_PARAMS)Marshal.PtrToStructure(m.LParam, typeof(NCCALCSIZE_PARAMS));
                    int pad = SystemInformation.FrameBorderSize.Width + SystemInformation.BorderSize.Width + 3;
                    p.r0.left += pad; p.r0.top += pad; p.r0.right -= pad; p.r0.bottom -= pad;
                    Marshal.StructureToPtr(p, m.LParam, false);
                }
                m.Result = IntPtr.Zero;
                return;
            }
            if (m.Msg == WM_NCHITTEST && WindowState == FormWindowState.Normal)
            {
                base.WndProc(ref m);
                Point pt = PointToClient(Cursor.Position);
                const int g = 6;
                bool l = pt.X < g, r = pt.X >= ClientSize.Width - g, t = pt.Y < g, b = pt.Y >= ClientSize.Height - g;
                if (t && l) { m.Result = (IntPtr)13; return; }
                if (t && r) { m.Result = (IntPtr)14; return; }
                if (b && l) { m.Result = (IntPtr)16; return; }
                if (b && r) { m.Result = (IntPtr)17; return; }
                if (l) { m.Result = (IntPtr)10; return; }
                if (r) { m.Result = (IntPtr)11; return; }
                if (t) { m.Result = (IntPtr)12; return; }
                if (b) { m.Result = (IntPtr)15; return; }
                return;
            }
            base.WndProc(ref m);
        }

        private bool petMode;
        private readonly System.Windows.Forms.Timer petPointer = new System.Windows.Forms.Timer();
        private Point? lastPetPoint;
        private Size lastPetSize;
        private readonly System.Diagnostics.Stopwatch petSample = System.Diagnostics.Stopwatch.StartNew();
        private void TrackPetPointer(object sender, EventArgs e)
        {
            if (!petMode || !Visible || WindowState == FormWindowState.Minimized || web.CoreWebView2 == null) return;
            Point pt = web.PointToClient(Cursor.Position);
            Rectangle r = web.ClientRectangle;
            // Keyed pixels pass clicks through, even inside the client rectangle.
            if (r.Width <= 0 || r.Height <= 0) return;
            if (pt == lastPetPoint && r.Size == lastPetSize && petSample.ElapsedMilliseconds < 400) return;
            petSample.Restart();
            lastPetSize = r.Size;
            lastPetPoint = pt;
            web.CoreWebView2.PostWebMessageAsString("pet:cursor:" + pt.X + ":" + pt.Y + ":" + r.Width + ":" + r.Height);
        }
        private readonly System.Windows.Forms.Timer displayWatch = new System.Windows.Forms.Timer();
        private string powerHint;
        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr handle, out RECT rect);
        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr handle, ref Point origin);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr handle, StringBuilder name, int size);
        [DllImport("user32.dll")]
        private static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")]
        private static extern IntPtr GetDesktopWindow();

        private bool CoversScreen(IntPtr foreground, Rectangle screen)
        {
            if (foreground == IntPtr.Zero || foreground == Handle ||
                foreground == GetShellWindow() || foreground == GetDesktopWindow()) return false;
            // A maximized window's resize borders can extend beyond the work area.
            RECT client;
            Point origin = Point.Empty;
            if (!GetClientRect(foreground, out client) || !ClientToScreen(foreground, ref origin) ||
                !new Rectangle(origin.X, origin.Y, client.right, client.bottom).Contains(screen)) return false;
            var name = new StringBuilder(256);
            if (GetClassName(foreground, name, name.Capacity) == 0) return false;
            return name.ToString() != "WorkerW" && name.ToString() != "Progman";
        }

        private static Rectangle FitWindow(Rectangle bounds, Rectangle area)
        {
            int w = Math.Min(bounds.Width, area.Width), h = Math.Min(bounds.Height, area.Height);
            return new Rectangle(Math.Max(area.Left, Math.Min(bounds.Left, area.Right - w)),
                Math.Max(area.Top, Math.Min(bounds.Top, area.Bottom - h)), w, h);
        }

        private void CheckDisplay(object sender, EventArgs args)
        {
            if (IsDisposed || !Visible || web == null || web.CoreWebView2 == null) return;
            var screen = Screen.FromControl(this);
            if (WindowState == FormWindowState.Normal && !Capture && !movingWindow &&
                (petMode ? !screen.WorkingArea.Contains(Bounds) : !screen.WorkingArea.IntersectsWith(Bounds)))
                Bounds = FitWindow(Bounds, screen.WorkingArea);
            bool covered = !petMode && CoversScreen(GetForegroundWindow(), screen.Bounds);
            if (petMode && !TopMost) TopMost = true;
            string hint = covered ? "fullscreen" :
                SystemInformation.PowerStatus.PowerLineStatus == PowerLineStatus.Offline ? "battery" : "normal";
            if (powerHint == hint || !IsLocalPage(web.CoreWebView2.Source)) return;
            web.CoreWebView2.PostWebMessageAsString("display:" + hint);
            powerHint = hint;
        }
        private Rectangle mainBounds;
        private static readonly Color PetKey = Color.FromArgb(16, 28, 37);
        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);
        private int PetPixels(int logical)
        {
            // DPI-unaware windows receive 96 here and virtualized WorkingArea coordinates.
            try { return (int)Math.Round(logical * Math.Max(96u, GetDpiForWindow(Handle)) / 96.0); }
            catch (EntryPointNotFoundException) { return logical; }
        }
        private bool mainMaximized;
        private FormBorderStyle mainBorder = FormBorderStyle.Sizable;

        private void SetPetMode(bool enabled)
        {
            if (petMode == enabled) return;
            if (enabled)
            {
                mainMaximized = WindowState == FormWindowState.Maximized;
                mainBounds = mainMaximized ? RestoreBounds : Bounds;
                mainBorder = FormBorderStyle;
                Rectangle area = Screen.FromControl(this).WorkingArea;
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.None;
                int w = PetPixels(304), h = PetPixels(508), gap = PetPixels(24);
                MinimumSize = new Size(Math.Min(area.Width, PetPixels(184)), Math.Min(area.Height, PetPixels(300)));
                Bounds = FitWindow(new Rectangle(area.Right - gap - w, area.Bottom - gap - h, w, h), area);
                TransparencyKey = Color.Empty;
                BackColor = Color.Black;
                web.DefaultBackgroundColor = Color.Transparent;
                TopMost = true;
                try
                {
                    int noRound = 1, noBorder = unchecked((int)0xFFFFFFFE);
                    DwmSetWindowAttribute(Handle, 33, ref noRound, 4);
                    DwmSetWindowAttribute(Handle, 34, ref noBorder, 4);
                    var glass = new MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };
                    DwmExtendFrameIntoClientArea(Handle, ref glass);
                }
                catch { }
            }
            else
            {
                TopMost = false;
                TransparencyKey = Color.Empty;
                BackColor = Color.FromArgb(16, 19, 35);
                web.DefaultBackgroundColor = BackColor;
                FormBorderStyle = mainBorder;
                MinimumSize = new Size(460, 620);
                try
                {
                    var noGlass = new MARGINS { Left = 0, Right = 0, Top = 0, Bottom = 0 };
                    DwmExtendFrameIntoClientArea(Handle, ref noGlass);
                    int round = 2, border = ColorTranslator.ToWin32(Color.FromArgb(62, 66, 82));
                    DwmSetWindowAttribute(Handle, 33, ref round, 4);
                    DwmSetWindowAttribute(Handle, 34, ref border, 4);
                }
                catch { }
                if (!mainBounds.IsEmpty) Bounds = FitWindow(mainBounds, Screen.FromRectangle(mainBounds).WorkingArea);
                if (mainMaximized) WindowState = FormWindowState.Maximized;
                Activate();
            }
            petPointer.Stop();
            lastPetPoint = null;
            petMode = enabled;
            CheckDisplay(null, EventArgs.Empty);
            web.CoreWebView2.PostWebMessageAsString(enabled ? "pet:on" : "pet:off");
        }

        private bool voyageOpen;
        private async void LaunchVoyage(string request)
        {
            string prefix="voyage:";
            Guid id;
            if(request.Length>32 && request[32]==':' && Guid.TryParseExact(request.Substring(0,32),"N",out id)){
                prefix+=request.Substring(0,33);
                request=request.Substring(33);
            }
            string result="busy";
            if (!voyageOpen) {
                voyageOpen=true;
                try { result=await System.Threading.Tasks.Task.Run(()=>Voyage.Play(request)); }
                catch(Exception) { result="start"; }
                finally { voyageOpen=false; }
            }
            try {
                if(IsDisposed || web.IsDisposed || web.CoreWebView2==null || !IsLocalPage(web.CoreWebView2.Source))return;
                if(result!="busy" && !petMode && Visible){
                    if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
                    Activate();
                }
                if(prefix=="voyage:" && (result=="start" || result=="exit"))result="error";
                web.CoreWebView2.PostWebMessageAsString(prefix+result);
            } catch(InvalidOperationException) {} catch(System.Runtime.InteropServices.COMException) {}
        }
        private void WindowChromeMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            if (!IsLocalPage(e.Source)) return;
            try
            {
                string msg = e.TryGetWebMessageAsString();
                // Leave WebView2's event callback before entering Windows' modal move loop.
                if (msg == "win:drag") BeginInvoke((Action)delegate {
                    if (IsDisposed || (Control.MouseButtons & MouseButtons.Left) == 0) return;
                    ReleaseCapture(); SendMessage(Handle, 0x00A1, (IntPtr)2, IntPtr.Zero);
                });
                else if (msg == "pet:track" && petMode) petPointer.Start();
                else if (msg == "pet:stop") { petPointer.Stop(); lastPetPoint = null; }
                else if (msg == "win:pet") SetPetMode(true);
                else if (msg == "win:restore") SetPetMode(false);
                else if (msg == "win:pin" && petMode) { TopMost = !TopMost; web.CoreWebView2.PostWebMessageAsString(TopMost ? "pet:pinned:1" : "pet:pinned:0"); }
                else if (msg.StartsWith("voyage:",StringComparison.Ordinal)) LaunchVoyage(msg.Substring(7));
                else if (msg == "win:min") WindowState = FormWindowState.Minimized;
                else if (msg == "win:max") WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
                else if (msg == "win:close") Close();
            }
            catch { }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int dark = 1;
                if (DwmSetWindowAttribute(Handle, 20, ref dark, 4) != 0)
                    DwmSetWindowAttribute(Handle, 19, ref dark, 4);
                int round = 2;
                int border = ColorTranslator.ToWin32(Color.FromArgb(62, 66, 82));
                int caption = ColorTranslator.ToWin32(Color.FromArgb(12, 19, 36));
                int text = ColorTranslator.ToWin32(Color.FromArgb(244, 236, 220));
                DwmSetWindowAttribute(Handle, 33, ref round, 4);
                DwmSetWindowAttribute(Handle, 34, ref border, 4);
                DwmSetWindowAttribute(Handle, 35, ref caption, 4);
                DwmSetWindowAttribute(Handle, 36, ref text, 4);
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        }

        private readonly System.Windows.Forms.Timer captionTimer=new System.Windows.Forms.Timer();
        private bool brightCaption, quietCaption;
        private void TintCaption() {
            captionTimer.Stop();
            if(!Visible||!IsHandleCreated||WindowState==FormWindowState.Minimized)return;
            int cap=ColorTranslator.ToWin32(Color.FromArgb(12,19,36));
            int edge=ColorTranslator.ToWin32(Color.FromArgb(62,66,82));
            int text=ColorTranslator.ToWin32(Color.FromArgb(244,236,220));
            try{
                DwmSetWindowAttribute(Handle,35,ref cap,4);
                DwmSetWindowAttribute(Handle,34,ref edge,4);
                DwmSetWindowAttribute(Handle,36,ref text,4);
            }catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
        }

        private void InitTray()
        {
            try
            {
                tray = new NotifyIcon();
                Assembly self = Assembly.GetExecutingAssembly();
                Stream ico = self.GetManifestResourceStream("app.ico");
                if (ico != null) tray.Icon = new Icon(ico);
                tray.Text = "潮汐 · 小鱼丸";
                tray.Visible = false;
                tray.BalloonTipClicked += delegate {
                    Show();
                    if(WindowState==FormWindowState.Minimized) WindowState=FormWindowState.Normal;
                    Activate();
                    if(web.CoreWebView2!=null)web.CoreWebView2.PostWebMessageAsString("tide:open");
                };

                var menu = new ContextMenuStrip();
                menu.Items.Add("打开潮汐", null, delegate
                {
                    Show();
                    WindowState = FormWindowState.Normal;
                    Activate();
                    tray.Visible = false;
                });
                menu.Items.Add("重载页面", null, delegate
                {
                    try { if (web != null && web.CoreWebView2 != null) web.CoreWebView2.Reload(); }
                    catch (Exception) { }
                });
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add("退出", null, delegate
                {
                    tray.Visible = false;
                    tray.Dispose();
                    Application.Exit();
                });
                tray.ContextMenuStrip = menu;
                tray.DoubleClick += delegate
                {
                    Show();
                    WindowState = FormWindowState.Normal;
                    Activate();
                    tray.Visible = false;
                };
            }
            catch (Exception) { }
        }

        private static string BoundsFile()
        {
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Chaoxi");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "win.txt");
            }
            catch (Exception) { return null; }
        }

        private void TryRestoreBounds()
        {
            try
            {
                string f = BoundsFile();
                if (f == null || !File.Exists(f)) return;
                string[] p = File.ReadAllText(f).Split(',');
                if (p.Length < 4) return;
                int x = int.Parse(p[0]), y = int.Parse(p[1]);
                int w = int.Parse(p[2]), h = int.Parse(p[3]);
                if (w < 400 || h < 400) return;
                Rectangle r = new Rectangle(x, y, w, h);
                r = FitWindow(r, Screen.FromRectangle(r).WorkingArea);
                StartPosition = FormStartPosition.Manual;
                Bounds = r;
            }
            catch (Exception) { }
        }

        private void SaveBounds()
        {
            try
            {
                string f = BoundsFile();
                if (f == null) return;
                Rectangle r = petMode ? mainBounds : (WindowState == FormWindowState.Normal ? Bounds : RestoreBounds);
                File.WriteAllText(f, string.Format("{0},{1},{2},{3}",
                    r.X, r.Y, r.Width, r.Height));
            }
            catch (Exception) { }
        }

        private NotifyIcon tray;
        private readonly System.Windows.Forms.Timer pulse=new System.Windows.Forms.Timer();
        private bool observe;
        private string seenCategory="";
        private DateTime lastShown=DateTime.MinValue;
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
        private bool IsLocalPage(string url) {
            Uri u;
            return Uri.TryCreate(url,UriKind.Absolute,out u) && u.GetLeftPart(UriPartial.Path)=="http://127.0.0.1:"+Boot.PORT+"/";
        }
        private void PulseTick(object sender,EventArgs args) {
            try {
                if(web==null||web.CoreWebView2==null||!IsLocalPage(web.CoreWebView2.Source))return;
                if(WindowState==FormWindowState.Minimized)web.CoreWebView2.PostWebMessageAsString("tide:poll");
                if(!observe)return;
                uint pid;
                GetWindowThreadProcessId(GetForegroundWindow(),out pid);
                string category="";
                using(var proc=System.Diagnostics.Process.GetProcessById((int)pid)){
                    switch(proc.ProcessName.ToLowerInvariant()){
                        case "code":case "devenv":case "pycharm64":case "idea64":case "winword":case "excel":case "powerpnt":case "wps":category="work";break;
                        case "photoshop":case "blender":case "krita":case "clipstudiopaint":category="art";break;
                        case "spotify":case "cloudmusic":case "qqmusic":category="music";break;
                        case "vlc":case "mpv":case "potplayermini64":case "bilibili":category="video";break;
                        case "minecraft":case "league of legends":case "cs2":case "yuanshen":case "starrail":category="game";break;
                        case "acrord32":case "sumatrapdf":category="read";break;
                    }
                }
                if(category.Length>0 && seenCategory==category)web.CoreWebView2.PostWebMessageAsString("activity:"+category);
                seenCategory=category;
            }catch{}
        }
        // Queried only while the local developer panel is open. FILETIME is in 100 ns units.
        [DllImport("kernel32.dll")]
        static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        private void ReadCpu(object sender, CoreWebView2WebMessageReceivedEventArgs e) {
            if (!IsLocalPage(e.Source)) return;
            try {
                if (e.TryGetWebMessageAsString() != "tide:cpu") return;
                long idle, kernel, user;
                if (GetSystemTimes(out idle, out kernel, out user))
                    web.CoreWebView2.PostWebMessageAsString("tide:cpu:"+idle+":"+(kernel+user));
            } catch (InvalidOperationException) { }
        }
        private void PresenceMessage(object sender,CoreWebView2WebMessageReceivedEventArgs e) {
            if(!IsLocalPage(e.Source))return;
            try{
                string msg=e.TryGetWebMessageAsString();
                if(msg!=null&&msg.StartsWith("tide:caption:",StringComparison.Ordinal)){
                    brightCaption=msg.Contains(":light:");
                    quietCaption=msg.EndsWith(":still",StringComparison.Ordinal);
                    captionTimer.Enabled=!quietCaption;TintCaption();return;
                }
                if(msg=="tide:observe"||msg=="tide:pause"){observe=msg=="tide:observe";seenCategory="";return;}
                if(msg!="tide:message"||tray==null||(DateTime.UtcNow-lastShown).TotalSeconds<2)return;
                lastShown=DateTime.UtcNow;
                tray.Visible=true;
                tray.ShowBalloonTip(5000,"小鱼丸","有一条新消息，点这里回到潮汐",ToolTipIcon.Info);
            }catch{}
        }
        private WebView2 web;
        private Panel errPanel;
        private Label errTitle;
        private Label errDesc;
        private Button retryButton;
        private bool initializing;

        public MainForm()
        {
            Text = "潮汐 2.8.5 · 小鱼丸";
            Width = 1180;
            Height = 860;
            MinimumSize = new Size(460, 620);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(16, 19, 35);
            Font = new Font("Microsoft YaHei UI", 9f);
#if CHAOXI_SMOKE
            Size = new Size(1228, 1100);
            FormClosing += delegate { StopListening(); };
#else
            TryRestoreBounds();
            FormClosing += delegate { StopListening(); SaveBounds(); };
#endif
            Deactivate += delegate {
                if (askingMicPermission) return;
                StopListening();
                if (web != null && !web.IsDisposed && web.CoreWebView2 != null)
                    web.CoreWebView2.PostWebMessageAsString("speech:inactive");
            };

            try
            {
                Assembly self = Assembly.GetExecutingAssembly();
                Stream ico = self.GetManifestResourceStream("app.ico");
                if (ico != null) Icon = new Icon(ico);
            }
            catch (Exception) { }

            ShowInTaskbar = true;
            petPointer.Interval = 20;
            petPointer.Tick += TrackPetPointer;
            captionTimer.Interval=64;captionTimer.Tick+=delegate{TintCaption();};
            Shown+=delegate{TintCaption();};
            Resize += delegate { if(WindowState==FormWindowState.Minimized) StopListening(); };
#if !CHAOXI_SMOKE
            InitTray();
            displayWatch.Interval=900;
            displayWatch.Tick+=CheckDisplay;
            displayWatch.Start();
            pulse.Interval=15000;
            pulse.Tick+=PulseTick;
            pulse.Start();
#endif
            web = new WebView2();
            web.Dock = DockStyle.Fill;
            web.DefaultBackgroundColor = Color.FromArgb(16, 19, 35);
            Controls.Add(web);

            BuildErrorPanel();
            Controls.Add(errPanel);
            errPanel.Visible = false;

            web.CoreWebView2InitializationCompleted += OnInit;
            web.NavigationCompleted += OnNav;

            Shown += delegate { InitializeBrowser(); };
        }

        private async void InitializeBrowser()
        {
            if (initializing) return;
            initializing = true;
            ShowStartupPanel("正在打开潮汐", "正在启动聊天界面。", false);
            Exception firstError = null;
            try
            {
                string userDataFolder = Path.Combine(Boot.CacheRoot, "UserData");
#if CHAOXI_SMOKE
                string[] testArgs = Environment.GetCommandLineArgs();
                if (testArgs.Length == 3 && (testArgs[1] == "--smoke" || testArgs[1] == "--stage-benchmark"))
                    userDataFolder = Path.Combine(Path.GetDirectoryName(testArgs[2]), "webview-test");
#endif
                Directory.CreateDirectory(userDataFolder);
                CoreWebView2EnvironmentOptions options=null;
#if CHAOXI_SMOKE
                options=new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required --mute-audio");
#endif
                var environment = await CoreWebView2Environment.CreateAsync(null, userDataFolder, options);
                await web.EnsureCoreWebView2Async(environment);
            }
            catch (Exception error)
            {
                firstError = error;
            }
            if (firstError != null)
            {
                LogStartupError("潮汐初始化失败(主目录)", firstError.ToString());
#if !CHAOXI_SMOKE
                try
                {
                    string fallbackFolder = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "Chaoxi", "Cache", "UserData-v2");
                    Directory.CreateDirectory(fallbackFolder);
                    var fallbackEnv = await CoreWebView2Environment.CreateAsync(null, fallbackFolder, null);
                    await web.EnsureCoreWebView2Async(fallbackEnv);
                    initializing = false;
                    return;
                }
                catch (Exception fallbackError)
                {
                    LogStartupError("潮汐初始化失败(备用目录)", fallbackError.ToString());
                    if (!IsDisposed) ShowError("潮汐初始化失败", fallbackError.Message);
                    initializing = false;
                    return;
                }
#endif
                if (!IsDisposed) ShowError("潮汐初始化失败", firstError.Message);
            }
            initializing = false;
        }

        private void BuildErrorPanel()
        {
            errPanel = new Panel();
            errPanel.Dock = DockStyle.Fill;
            errPanel.BackColor = Color.FromArgb(16, 19, 35);

            TableLayoutPanel t = new TableLayoutPanel();
            t.Dock = DockStyle.Fill;
            t.ColumnCount = 1;
            t.RowCount = 4;
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 42f));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            t.RowStyles.Add(new RowStyle(SizeType.Percent, 58f));
            errPanel.Controls.Add(t);

            errTitle = new Label();
            errTitle.Text = "连不上";
            errTitle.Font = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold);
            errTitle.ForeColor = Color.FromArgb(240, 242, 255);
            errTitle.AutoSize = true;
            errTitle.Anchor = AnchorStyles.None;
            t.Controls.Add(errTitle, 0, 1);

            Panel row = new Panel();
            row.AutoSize = true;
            row.Anchor = AnchorStyles.None;
            t.Controls.Add(row, 0, 2);

            errDesc = new Label();
            errDesc.Text = "检查一下网络。";
            errDesc.Font = new Font("Microsoft YaHei UI", 9f);
            errDesc.ForeColor = Color.FromArgb(164, 176, 206);
            errDesc.AutoSize = true;
            errDesc.Location = new Point(0, 6);
            row.Controls.Add(errDesc);

            retryButton = new Button();
            retryButton.Text = "重试";
            retryButton.AutoSize = true;
            retryButton.FlatStyle = FlatStyle.System;
            retryButton.Location = new Point(0, 40);
            retryButton.Click += delegate
            {
                if (web.CoreWebView2 == null) InitializeBrowser();
                else LoadHome();
            };
            row.Controls.Add(retryButton);
        }

        private void OnInit(object sender, CoreWebView2InitializationCompletedEventArgs e)
        {
            if (!e.IsSuccess)
            {
                string detail = e.InitializationException != null ? e.InitializationException.Message : "试试重装 Edge WebView2 Runtime。";
                LogStartupError("WebView2 初始化失败", e.InitializationException != null ? e.InitializationException.ToString() : detail);
                ShowError("WebView2 初始化失败", detail);
                return;
            }
            try
            {
                CoreWebView2Settings s = web.CoreWebView2.Settings;
                s.UserAgent = s.UserAgent + " ChaoxiWindows";
                web.CoreWebView2.WebMessageReceived += ReadCpu;
                web.CoreWebView2.WebMessageReceived += WindowChromeMessage;
                web.CoreWebView2.NavigationStarting += delegate { powerHint=null; if (petMode) SetPetMode(false); };
#if CHAOXI_SMOKE
                web.CoreWebView2.WebMessageReceived += delegate(object source, CoreWebView2WebMessageReceivedEventArgs message) {
                    string request=message.TryGetWebMessageAsString();
                    if (request!=null && request.StartsWith("mic:start:"))
                        web.CoreWebView2.PostWebMessageAsString("speech:"+request.Substring(10)+":模拟海风");
                };
#else
                web.CoreWebView2.WebMessageReceived += MicrophoneMessage;
                web.CoreWebView2.WebMessageReceived += PresenceMessage;
#endif
                web.CoreWebView2.NavigationStarting += delegate { StopListening(); };
                s.AreDefaultContextMenusEnabled = true;
                s.AreDevToolsEnabled = false;
                s.IsStatusBarEnabled = false;
                s.IsZoomControlEnabled = false;
            }
            catch (Exception) { }
            LoadHome();
        }

        private int micRequest;
        private SpeechRecognitionEngine mic;
        private bool micAllowed, askingMicPermission;
        private void StopListening()
        {
            micRequest=0;
            SpeechRecognitionEngine engine=mic;
            mic=null;
            if (engine!=null) {
                try { engine.RecognizeAsyncCancel(); } catch { }
                engine.Dispose();
            }
        }
        private void ReportSpeech(int id, string result)
        {
            if (micRequest!=id || IsDisposed) return;
            StopListening();
            if (web.CoreWebView2!=null && Visible && WindowState!=FormWindowState.Minimized)
                web.CoreWebView2.PostWebMessageAsString("speech:"+id+":"+result);
        }
        private void MicrophoneMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string root="http://127.0.0.1:"+Boot.PORT+"/";
            Uri origin;
            if (!Uri.TryCreate(e.Source,UriKind.Absolute,out origin) || origin.GetLeftPart(UriPartial.Path)!=root) return;
            string value;
            try { value=e.TryGetWebMessageAsString(); } catch { return; }
            if (String.IsNullOrEmpty(value)||!value.StartsWith("mic:")) return;
            string[] tokens=value.Split(':');
            int id;
            if (tokens.Length!=3 || !Int32.TryParse(tokens[2],out id) || id<=0) return;
            if (tokens[1]=="cancel") { if (id==micRequest) StopListening(); return; }
            if (tokens[1]!="start" || ActiveForm!=this || WindowState==FormWindowState.Minimized || !Visible) return;
            StopListening();
            micRequest=id;
            if (!micAllowed) {
                askingMicPermission=true;
                try { micAllowed=MessageBox.Show(this,"使用本机麦克风识别中文，原始音频留在本机。默认先确认文字。开启连续对话后会自动发出识别文字，并在每次播放结束后再次收音，点挂断可停止。","开启语音输入",MessageBoxButtons.OKCancel,MessageBoxIcon.Question)==DialogResult.OK; }
                finally { askingMicPermission=false; }
            }
            if (!micAllowed) { ReportSpeech(id,"!已取消语音输入"); return; }
            if (micRequest!=id) return;
            System.Threading.Tasks.Task.Run(delegate {
                SpeechRecognitionEngine engine=null;
                try {
                    engine=new SpeechRecognitionEngine(new System.Globalization.CultureInfo("zh-CN"));
                    engine.LoadGrammar(new DictationGrammar());
                    engine.InitialSilenceTimeout=TimeSpan.FromSeconds(7);
                    engine.EndSilenceTimeout=TimeSpan.FromMilliseconds(580);
                    engine.RecognizeCompleted += delegate(object obj, RecognizeCompletedEventArgs info) {
                        string transcript=info.Error==null && !info.Cancelled && info.Result!=null && info.Result.Confidence>=.4
                            ?info.Result.Text:"!没有听清，再试一次？";
                        if (!IsDisposed) BeginInvoke((Action)delegate { if (mic==obj) ReportSpeech(id,transcript); });
                    };
                    BeginInvoke((Action)delegate {
                        if (micRequest!=id || !Visible) { engine.Dispose(); return; }
                        mic=engine;
                        try {
                            engine.SetInputToDefaultAudioDevice();
                            engine.RecognizeAsync(RecognizeMode.Single);
                        } catch { ReportSpeech(id,"!无法访问麦克风，请检查设备权限"); }
                    });
                } catch {
                    if (engine!=null)engine.Dispose();
                    if (!IsDisposed) BeginInvoke((Action)delegate { ReportSpeech(id,"!本机中文语音识别未就绪"); });
                }
            });
        }

        private void LoadHome()
        {
            try
            {
                ShowStartupPanel("正在打开潮汐", "正在加载聊天界面。", false);
                if (!Boot.LocalOk) Boot.LocalOk = LocalServer.Start(Boot.PORT);
                if (!Boot.LocalOk)
                {
                    ShowError("潮汐的本地端口正在使用",
                              "如果另一个潮汐窗口已打开，请关闭它后点重试。");
                    return;
                }
                string url = "http://127.0.0.1:" + Boot.PORT + "/";
                if (web.CoreWebView2 != null) web.CoreWebView2.Navigate(url);
                else web.Source = new Uri(url);
            }
            catch (Exception)
            {
                ShowError("打不开", "网络或服务器有问题。");
            }
        }

        private void OnNav(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (!e.IsSuccess)
            {
                ShowError("连不上", "点重试。断网时会显示上一次的数据。");
                return;
            }
            HideError();
            powerHint = null;
            CheckDisplay(null, EventArgs.Empty);
#if CHAOXI_SMOKE
            WriteSmokeReport();
#endif
        }

#if CHAOXI_SMOKE
        private bool smokeStarted;
        private async void WriteSmokeReport()
        {
            string[] args = Environment.GetCommandLineArgs();
            if (args.Length != 3 || (args[1] != "--smoke" && args[1] != "--stage-benchmark") || smokeStarted) return;
            smokeStarted = true;
            try
            {
                if (args[1] == "--stage-benchmark" && Environment.GetEnvironmentVariable("CHAOXI_CAPTURE_ACTIONS")=="1")
                    await web.ExecuteScriptAsync("window.__captureActions=true;");
                else if (args[1] == "--stage-benchmark")
                    await web.ExecuteScriptAsync("window.__stageBenchmark=true;");
                else
                    web.CoreWebView2.WebMessageReceived += async delegate(object sender, CoreWebView2WebMessageReceivedEventArgs message)
                    {
                        string name = message.TryGetWebMessageAsString();
                        if (name=="test-desktop") {
                            await web.CoreWebView2.CallDevToolsProtocolMethodAsync("Emulation.setDeviceMetricsOverride","{\"width\":1228,\"height\":1100,\"deviceScaleFactor\":1,\"mobile\":false}");
                            return;
                        }
                        if (name=="test-narrow" || name=="test-wide") {
                            if(name=="test-narrow")
                                await web.CoreWebView2.CallDevToolsProtocolMethodAsync("Emulation.setDeviceMetricsOverride","{\"width\":390,\"height\":745,\"deviceScaleFactor\":1,\"mobile\":false}");
                            else await web.CoreWebView2.CallDevToolsProtocolMethodAsync("Emulation.clearDeviceMetricsOverride","{}");
                            return;
                        }
                        if (!System.Text.RegularExpressions.Regex.IsMatch(name, @"^flow-[0-9]{2}$") && name != "bubble-night-preview" && name != "bubble-day-preview" && name != "chat-night-preview" && name != "skip-preview" && name != "chat-play-preview" && name != "photo-preview" && name != "bed-preview" && name != "kitchen-preview" && name != "study-preview" && name != "lounge-preview" && name != "bath-preview" && name != "laundry-preview" && name != "curtain-preview" && name != "roof-preview" && name != "swing-preview" && name != "garden-preview" && name != "floor-preview" && name != "weather-preview" && name != "wardrobe-preview" && name != "voice-preview" && name != "habit-preview" && name != "night-preview" && name != "narrow-preview" && name != "chat-preview" && name != "star-preview" && name != "sea-preview" && name != "house-preview" &&
                            name != "uterus-preview" && name != "life-preview" && name != "console-preview" && name != "overview-preview") return;
                        try
                        {
                            using (var file = File.Create(Path.Combine(Path.GetDirectoryName(args[2]), name + ".png")))
                                await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, file);
                        }
                        catch (Exception) { }
#if CHAOXI_QUICK_UI
                        if(name.StartsWith("flow-")) await web.ExecuteScriptAsync("window.__lastFrame='"+name+"';");
#endif
                    };
#if CHAOXI_QUICK_UI
                await web.ExecuteScriptAsync("window.__quickUI=true;");
#endif
#if CHAOXI_ROOM_UI
                await web.ExecuteScriptAsync("window.__roomUI=true;");
#endif
                using (var script = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("qa.smoke.js")))
                    await web.ExecuteScriptAsync(script.ReadToEnd());
                string result = "";
                for (int attempt = 0; attempt < 680; attempt++)
                {
                    await System.Threading.Tasks.Task.Delay(650);
                    result = await web.ExecuteScriptAsync("window.__desktopSmoke || null");
                    File.WriteAllText(args[2], result, Encoding.UTF8);
                    if (result.IndexOf("\"complete\":true", StringComparison.Ordinal) >= 0) break;
                }
            }
            catch (Exception error)
            {
                File.WriteAllText(args[2], error.ToString(), Encoding.UTF8);
            }
            finally { if (!IsDisposed) Close(); }
        }
#endif

        private static void LogStartupError(string title, string detail)
        {
            try
            {
                Directory.CreateDirectory(Boot.CacheRoot);
                File.AppendAllText(
                    Path.Combine(Boot.CacheRoot, "startup-error.log"),
                    DateTime.Now.ToString("s") + " [" + title + "] LocalOk=" + Boot.LocalOk + "\r\n" + detail + "\r\n---\r\n",
                    Encoding.UTF8);
            }
            catch (Exception) { }
        }

        private void ShowError(string title, string desc)
        {
            ShowStartupPanel(title, desc, true);
        }

        private void ShowStartupPanel(string title, string desc, bool canRetry)
        {
            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate { ShowStartupPanel(title, desc, canRetry); });
                return;
            }
            retryButton.Visible = canRetry;
            errTitle.Text = title;
            errDesc.Text = desc;
            errPanel.Visible = true;
            errPanel.BringToFront();
        }

        private void HideError()
        {
            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)delegate { HideError(); });
                return;
            }
            errPanel.Visible = false;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { if (web != null) web.Dispose(); } catch (Exception) { }
            displayWatch.Dispose();
            pulse.Dispose(); if(tray!=null)tray.Dispose();
            petPointer.Dispose();
            captionTimer.Dispose();
            base.OnFormClosed(e);
        }
    }
}
