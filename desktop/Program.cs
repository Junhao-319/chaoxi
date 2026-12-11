using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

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
        public static readonly string REMOTE = ReadServerUrl();

        private static string ReadServerUrl()
        {
            Uri url;
            var configured = Environment.GetEnvironmentVariable("CHAOXI_SERVER_URL");
            if (Uri.TryCreate(configured, UriKind.Absolute, out url) &&
                (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp))
                return url.AbsoluteUri.TrimEnd('/') + "/";
            return "";
        }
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
                if (pure.StartsWith("/api/") || pure.StartsWith("/img/") || pure.StartsWith("/physio/"))
                    Proxy(ctx, raw);
                else
                    StaticFile(ctx, pure);
            }
            catch (Exception)
            {
                try { ctx.Response.StatusCode = 500; ctx.Response.Close(); } catch (Exception) { }
            }
        }

        private static void Proxy(HttpListenerContext ctx, string raw)
        {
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
                bool vendor = name.StartsWith("stage-assets/original/vendor/");
                response.Headers["Cache-Control"] = vendor ? "no-cache" :
                    (name.StartsWith("stage-assets/model/") && !name.EndsWith(".json")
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

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int dark = 1;
                if (DwmSetWindowAttribute(Handle, 20, ref dark, 4) != 0)
                    DwmSetWindowAttribute(Handle, 19, ref dark, 4);
                int round = 2;
                int border = ColorTranslator.ToWin32(Color.FromArgb(48, 65, 88));
                int caption = ColorTranslator.ToWin32(Color.FromArgb(16, 29, 43));
                int text = ColorTranslator.ToWin32(Color.FromArgb(235, 242, 252));
                DwmSetWindowAttribute(Handle, 33, ref round, 4);
                DwmSetWindowAttribute(Handle, 34, ref border, 4);
                DwmSetWindowAttribute(Handle, 35, ref caption, 4);
                DwmSetWindowAttribute(Handle, 36, ref text, 4);
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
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
                tray.Visible = true;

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
                bool visible = false;
                foreach (Screen sc in Screen.AllScreens)
                    if (sc.WorkingArea.IntersectsWith(r)) visible = true;
                if (!visible) return;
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
                Rectangle r = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                File.WriteAllText(f, string.Format("{0},{1},{2},{3}",
                    r.X, r.Y, r.Width, r.Height));
            }
            catch (Exception) { }
        }

        private NotifyIcon tray;
        private WebView2 web;
        private Panel errPanel;
        private Label errTitle;
        private Label errDesc;
        private Button retryButton;
        private bool initializing;

        public MainForm()
        {
            Text = "潮汐 2.5.14 · 小鱼丸";
            Width = 1180;
            Height = 860;
            MinimumSize = new Size(460, 620);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(11, 10, 18);
            Font = new Font("Microsoft YaHei UI", 9f);
            TryRestoreBounds();
            FormClosing += delegate { SaveBounds(); };

            try
            {
                Assembly self = Assembly.GetExecutingAssembly();
                Stream ico = self.GetManifestResourceStream("app.ico");
                if (ico != null) Icon = new Icon(ico);
            }
            catch (Exception) { }

            InitTray();
            Resize += delegate
            {
                if (WindowState == FormWindowState.Minimized && tray != null)
                {
                    Hide();
                    tray.Visible = true;
                    tray.ShowBalloonTip(1200, "潮汐", "我还在，点这里回来", ToolTipIcon.None);
                }
            };

            web = new WebView2();
            web.Dock = DockStyle.Fill;
            web.DefaultBackgroundColor = Color.FromArgb(11, 10, 18);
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
            try
            {
                string userDataFolder = Path.Combine(Boot.CacheRoot, "UserData");
#if CHAOXI_SMOKE
                string[] testArgs = Environment.GetCommandLineArgs();
                if (testArgs.Length == 3 && (testArgs[1] == "--smoke" || testArgs[1] == "--stage-benchmark"))
                    userDataFolder = Path.Combine(Path.GetDirectoryName(testArgs[2]), "webview-test");
#endif
                Directory.CreateDirectory(userDataFolder);
                var environment = await CoreWebView2Environment.CreateAsync(null, userDataFolder, null);
                await web.EnsureCoreWebView2Async(environment);
            }
            catch (Exception error)
            {
                if (!IsDisposed) ShowError("潮汐初始化失败", error.Message);
            }
            finally { initializing = false; }
        }

        private void BuildErrorPanel()
        {
            errPanel = new Panel();
            errPanel.Dock = DockStyle.Fill;
            errPanel.BackColor = Color.FromArgb(238, 243, 251);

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
            errTitle.ForeColor = Color.FromArgb(24, 32, 46);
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
            errDesc.ForeColor = Color.FromArgb(152, 162, 179);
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
                ShowError("WebView2 初始化失败", "试试重装 Edge WebView2 Runtime。");
                return;
            }
            try
            {
                CoreWebView2Settings s = web.CoreWebView2.Settings;
                s.AreDefaultContextMenusEnabled = true;
                s.AreDevToolsEnabled = false;
                s.IsStatusBarEnabled = false;
                s.IsZoomControlEnabled = false;
            }
            catch (Exception) { }
            LoadHome();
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
                if (args[1] == "--stage-benchmark")
                    await web.ExecuteScriptAsync("window.__stageBenchmark=true;");
                else
                    web.CoreWebView2.WebMessageReceived += async delegate(object sender, CoreWebView2WebMessageReceivedEventArgs message)
                    {
                        string name = message.TryGetWebMessageAsString();
                        if (name != "chat-preview" && name != "star-preview" && name != "sea-preview" && name != "house-preview" && name != "uterus-preview" && name != "life-preview" && name != "console-preview") return;
                        try
                        {
                            using (var file = File.Create(Path.Combine(Path.GetDirectoryName(args[2]), name + ".png")))
                                await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, file);
                        }
                        catch (Exception) { }
                    };
                using (var script = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("qa.smoke.js")))
                    await web.ExecuteScriptAsync(script.ReadToEnd());
                string result = "";
                for (int attempt = 0; attempt < 200; attempt++)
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
        }
#endif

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
            base.OnFormClosed(e);
        }
    }
}
