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
    private static final String HOME_REMOTE = "http://47.117.79.159/a/ed1d4aa0dd2/";
    private String home = HOME_REMOTE;

    private WebView web;
    private FrameLayout root;
    private ProgressBar bar;
    private LinearLayout errorBox;
    private long lastBack = 0;
    private boolean ready, jump;
    private final android.os.Handler reminders = new android.os.Handler(android.os.Looper.getMainLooper());
    private final Runnable checkInbox = new Runnable(){
        @Override public void run(){
            if(web!=null&&ready&&local(web.getUrl()))web.evaluateJavascript("window.tideCheckInbox?.()",null);
            reminders.postDelayed(this,25000);
        }
    };
    @Override protected void onPause(){
        reminders.removeCallbacks(checkInbox);
        reminders.postDelayed(checkInbox,15000);
        super.onPause();
    }
    private boolean local(String url){return url!=null && url.split("[?#]",2)[0].equals(HOME_LOCAL);}
    private void askAlerts(){
        if(Build.VERSION.SDK_INT>=33 && checkSelfPermission("android.permission.POST_NOTIFICATIONS")!=0)
            requestPermissions(new String[]{"android.permission.POST_NOTIFICATIONS"},77);
    }
    private void notifyReply(){
        if(Build.VERSION.SDK_INT>=33 && checkSelfPermission("android.permission.POST_NOTIFICATIONS")!=0)return;
        android.app.NotificationManager manager=getSystemService(android.app.NotificationManager.class);
        String channel="tide-chats";
        if(Build.VERSION.SDK_INT>=26)manager.createNotificationChannel(new android.app.NotificationChannel(channel,"小鱼丸的消息",android.app.NotificationManager.IMPORTANCE_HIGH));
        Intent i=new Intent(this,MainActivity.class).setAction("tide.open").addFlags(Intent.FLAG_ACTIVITY_CLEAR_TOP|Intent.FLAG_ACTIVITY_SINGLE_TOP);
        android.app.PendingIntent open=android.app.PendingIntent.getActivity(this,8,i,android.app.PendingIntent.FLAG_IMMUTABLE|android.app.PendingIntent.FLAG_UPDATE_CURRENT);
        android.app.Notification.Builder b=Build.VERSION.SDK_INT>=26?new android.app.Notification.Builder(this,channel):new android.app.Notification.Builder(this);
        manager.notify(8,b.setSmallIcon(android.R.drawable.ic_dialog_email).setContentTitle("小鱼丸").setContentText("有新消息，点这里回到潮汐").setContentIntent(open).setAutoCancel(true).setPriority(1).setDefaults(android.app.Notification.DEFAULT_SOUND).setVisibility(0).build());
    }
    private void showChat(){
        if(jump&&ready&&local(web.getUrl())){jump=false;web.evaluateJavascript("location.hash='#/chat'",null);}
    }
    @Override protected void onNewIntent(Intent i){super.onNewIntent(i);jump="tide.open".equals(i.getAction());showChat();}
    @Override protected void onResume(){super.onResume();reminders.removeCallbacks(checkInbox);if(ready&&web!=null&&local(web.getUrl())){showChat();readActivity();}}
    private boolean access(){
        android.app.AppOpsManager ops=getSystemService(android.app.AppOpsManager.class);
        return ops.checkOpNoThrow(android.app.AppOpsManager.OPSTR_GET_USAGE_STATS,android.os.Process.myUid(),getPackageName())==android.app.AppOpsManager.MODE_ALLOWED;
    }
    private void readActivity(){
        if(!getPreferences(0).getBoolean("company",false)||!access())return;
        new Thread(()->{
            try{
                long now=System.currentTimeMillis();
                android.app.usage.UsageEvents events=getSystemService(android.app.usage.UsageStatsManager.class).queryEvents(now-120000,now);
                android.app.usage.UsageEvents.Event ev=new android.app.usage.UsageEvents.Event();
                String kind="";
                while(events!=null && events.hasNextEvent()){
                    events.getNextEvent(ev);
                    if(ev.getEventType()!=1||getPackageName().equals(ev.getPackageName()))continue;
                    switch(ev.getPackageName()){
                        case "com.netease.cloudmusic":case "com.tencent.qqmusic":case "com.spotify.music":kind="music";break;
                        case "tv.danmaku.bili":case "com.google.android.youtube":case "com.ss.android.ugc.aweme":kind="video";break;
                        case "com.tencent.tmgp.sgame":case "com.miHoYo.Yuanshen":case "com.miHoYo.hkrpg":kind="game";break;
                        case "cn.wps.moffice_eng":case "com.microsoft.office.word":kind="work";break;
                        case "com.tencent.weread":case "com.amazon.kindle":kind="read";break;
                    }
                }
                final String value=kind;
                if(!value.isEmpty())runOnUiThread(()->{if(web!=null&&local(web.getUrl()))web.evaluateJavascript("window.tideActivity?.('"+value+"')",null);});
            }catch(Exception ignored){}
        }).start();
    }

    @SuppressLint("SetJavaScriptEnabled")
    @Override
    protected void onCreate(Bundle state) {
        super.onCreate(state);
        jump="tide.open".equals(getIntent().getAction());

        Window w = getWindow();
        w.addFlags(WindowManager.LayoutParams.FLAG_DRAWS_SYSTEM_BAR_BACKGROUNDS);
        w.setStatusBarColor(Color.parseColor("#101323"));
        if (Build.VERSION.SDK_INT >= 23) {
            w.getDecorView().setSystemUiVisibility(0);
        }

        root = new FrameLayout(this);
        root.setBackgroundColor(Color.parseColor("#101323"));

        web = new WebView(this);
        web.setLayoutParams(new FrameLayout.LayoutParams(
                ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.MATCH_PARENT));
        web.setBackgroundColor(Color.parseColor("#101323"));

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
                if ("tide".equals(scheme)){
                    if(!req.isForMainFrame()||!local(v.getUrl()))return true;
                    String cmd=u.getHost();
                    if("message".equals(cmd))notifyReply();
                    else if(req.hasGesture()){
                        if("permission".equals(cmd))askAlerts();
                        if("observe".equals(cmd)||"pause".equals(cmd))getPreferences(0).edit().putBoolean("company","observe".equals(cmd)).apply();
                        if("access".equals(cmd)||("observe".equals(cmd)&&!access())){
                            try{startActivity(new Intent(android.provider.Settings.ACTION_USAGE_ACCESS_SETTINGS));}catch(Exception ignored){}
                        }
                    }
                    return true;
                }
                if (scheme.startsWith("http")) return false;
                try { startActivity(new Intent(Intent.ACTION_VIEW, u)); } catch (Exception ignored) {}
                return true;
            }

            @Override
            public void onPageFinished(WebView v, String url) {
                if(local(url)&&!ready){ready=true;showChat();readActivity();
                    if(!getPreferences(0).getBoolean("asked",false)){getPreferences(0).edit().putBoolean("asked",true).apply();askAlerts();}
                }
                if (bar != null) bar.setVisibility(View.GONE);
                if (errorBox != null) errorBox.setVisibility(View.GONE);
            }

            @Override
            public void onReceivedError(WebView v, WebResourceRequest req, WebResourceError err) {
                if (!req.isForMainFrame()) return;
                // 本地服务万一没起来，别把用户卡在白屏，退回远程
                if (home.equals(HOME_LOCAL)) {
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
        web.loadUrl(home);
    }

    private int dp(int v) {
        return (int) (v * getResources().getDisplayMetrics().density + 0.5f);
    }

    private View buildError() {
        errorBox = new LinearLayout(this);
        errorBox.setOrientation(LinearLayout.VERTICAL);
        errorBox.setGravity(android.view.Gravity.CENTER);
        errorBox.setBackgroundColor(Color.parseColor("#101323"));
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
        reminders.removeCallbacks(checkInbox);
        if (web != null) {
            web.loadUrl("about:blank");
            web.destroy();
            web = null;
        }
        super.onDestroy();
    }
}
