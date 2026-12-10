package com.yg.cabinet;

import android.annotation.SuppressLint;
import android.app.Activity;
import android.content.Intent;
import android.graphics.Color;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.view.KeyEvent;
import android.view.View;
import android.view.ViewGroup;
import android.view.Window;
import android.view.WindowManager;
import android.webkit.CookieManager;
import android.webkit.WebChromeClient;
import android.webkit.WebResourceError;
import android.webkit.WebResourceRequest;
import android.webkit.WebSettings;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Button;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.ProgressBar;
import android.widget.TextView;
import android.widget.Toast;

public class MainActivity extends Activity {

    // 优先走本地服务：页面来自 APK 内部，断网也能开
    private static final String HOME_LOCAL = "http://127.0.0.1:" + LocalServer.PORT + "/";
    private static final String HOME_REMOTE = ServerConfig.BASE_URL;
    private String home = HOME_REMOTE;

    private WebView web;
    private FrameLayout root;
    private ProgressBar bar;
    private LinearLayout errorBox;
    private long lastBack = 0;

    @SuppressLint("SetJavaScriptEnabled")
    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);

        Window w = getWindow();
        w.addFlags(WindowManager.LayoutParams.FLAG_DRAWS_SYSTEM_BAR_BACKGROUNDS);
        w.setStatusBarColor(Color.parseColor("#11151d"));
        if (Build.VERSION.SDK_INT >= 23) {
            w.getDecorView().setSystemUiVisibility(0);
        }

        root = new FrameLayout(this);
        root.setBackgroundColor(Color.parseColor("#11151d"));

        web = new WebView(this);
        web.setLayoutParams(new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));
        web.setBackgroundColor(Color.parseColor("#11151d"));

        WebSettings s = web.getSettings();
        s.setJavaScriptEnabled(true);
        s.setDomStorageEnabled(true);
        s.setDatabaseEnabled(true);
        s.setAllowFileAccess(false);
        s.setLoadWithOverviewMode(true);
        s.setUseWideViewPort(true);
        s.setSupportZoom(false);
        s.setBuiltInZoomControls(false);
        s.setMixedContentMode(WebSettings.MIXED_CONTENT_ALWAYS_ALLOW);
        // 面板的语音是「点一下 → 先 async 取再 play」，手势上下文在 await 里丢了，
        // 默认设置会把 audio 挡掉。这里放开，点一次之后就能正常出声。
        s.setMediaPlaybackRequiresUserGesture(false);
        s.setCacheMode(WebSettings.LOAD_DEFAULT);
        s.setUserAgentString(s.getUserAgentString() + " CabinetApp/1.0");
        if (Build.VERSION.SDK_INT >= 21) {
            CookieManager.getInstance().setAcceptThirdPartyCookies(web, true);
        }
        CookieManager.getInstance().setAcceptCookie(true);

        web.setWebViewClient(new WebViewClient() {
            @Override
            public boolean shouldOverrideUrlLoading(WebView v, WebResourceRequest req) {
                Uri u = req.getUrl();
                String scheme = u.getScheme() == null ? "" : u.getScheme();
                if (scheme.startsWith("http")) return false;
                try { startActivity(new Intent(Intent.ACTION_VIEW, u)); } catch (Exception ignored) {}
                return true;
            }

            @Override
            public void onPageFinished(WebView v, String url) {
                if (bar != null) bar.setVisibility(View.GONE);
                if (errorBox != null) errorBox.setVisibility(View.GONE);
            }

            @Override
            public void onReceivedError(WebView v, WebResourceRequest req, WebResourceError err) {
                if (!req.isForMainFrame()) return;
                // 本地服务万一没起来，别把用户卡在白屏，退回远程
                if (home.equals(HOME_LOCAL) && !HOME_REMOTE.isEmpty()) {
                    home = HOME_REMOTE;
                    v.loadUrl(HOME_REMOTE);
                    return;
                }
                showError();
            }

            @Override
            public void onReceivedError(WebView v, int code, String desc, String failingUrl) {
                showError();
            }
        });

        web.setWebChromeClient(new WebChromeClient() {
            @Override
            public void onProgressChanged(WebView v, int p) {
                if (bar == null) return;
                bar.setVisibility(p < 100 ? View.VISIBLE : View.GONE);
                bar.setProgress(p);
            }
        });

        bar = new ProgressBar(this, null, android.R.attr.progressBarStyleHorizontal);
        bar.setMax(100);
        bar.setProgressTintList(android.content.res.ColorStateList.valueOf(
                Color.parseColor("#4a7ff5")));
        FrameLayout.LayoutParams blp = new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, dp(3));
        bar.setLayoutParams(blp);
        bar.setVisibility(View.GONE);

        root.addView(web);
        root.addView(bar);
        root.addView(buildError());
        setContentView(root);

        boolean ok = false;
        try { ok = LocalServer.start(getApplicationContext()); }
        catch (Throwable t) { ok = false; }
        home = ok ? HOME_LOCAL : HOME_REMOTE;
        if (home.isEmpty()) showError();
        else web.loadUrl(home);
    }

    private int dp(int v) {
        return (int) (v * getResources().getDisplayMetrics().density + 0.5f);
    }

    private View buildError() {
        errorBox = new LinearLayout(this);
        errorBox.setOrientation(LinearLayout.VERTICAL);
        errorBox.setGravity(android.view.Gravity.CENTER);
        errorBox.setBackgroundColor(Color.parseColor("#11151d"));
        errorBox.setVisibility(View.GONE);
        errorBox.setLayoutParams(new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));

        TextView t = new TextView(this);
        t.setText("连不上");
        t.setTextSize(20);
        t.setTextColor(Color.parseColor("#eef3fb"));
        t.setGravity(android.view.Gravity.CENTER);
        errorBox.addView(t);

        TextView d = new TextView(this);
        d.setText("检查一下网络，或者服务器那边没开。");
        d.setTextSize(13);
        d.setTextColor(Color.parseColor("#98a2b3"));
        d.setGravity(android.view.Gravity.CENTER);
        LinearLayout.LayoutParams dlp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        dlp.topMargin = dp(10);
        errorBox.addView(d, dlp);

        Button b = new Button(this);
        b.setText("重试");
        b.setAllCaps(false);
        LinearLayout.LayoutParams blp = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.WRAP_CONTENT, ViewGroup.LayoutParams.WRAP_CONTENT);
        blp.topMargin = dp(22);
        b.setLayoutParams(blp);
        b.setOnClickListener(new View.OnClickListener() {
            @Override
            public void onClick(View v) {
                errorBox.setVisibility(View.GONE);
                web.loadUrl(home);
            }
        });
        errorBox.addView(b);
        return errorBox;
    }

    private void showError() {
        runOnUiThread(new Runnable() {
            @Override
            public void run() {
                if (bar != null) bar.setVisibility(View.GONE);
                if (errorBox != null) errorBox.setVisibility(View.VISIBLE);
            }
        });
    }

    @Override
    public boolean onKeyDown(int code, KeyEvent e) {
        if (code == KeyEvent.KEYCODE_BACK) {
            if (web != null && web.canGoBack()) {
                web.goBack();
                return true;
            }
            long now = System.currentTimeMillis();
            if (now - lastBack < 2000) return super.onKeyDown(code, e);
            lastBack = now;
            Toast.makeText(this, "再按一次退出", Toast.LENGTH_SHORT).show();
            return true;
        }
        return super.onKeyDown(code, e);
    }

    @Override
    protected void onDestroy() {
        if (web != null) {
            web.loadUrl("about:blank");
            web.destroy();
            web = null;
        }
        super.onDestroy();
    }
}
