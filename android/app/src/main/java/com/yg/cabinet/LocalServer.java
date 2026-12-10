package com.yg.cabinet;

import android.content.Context;
import android.content.res.AssetManager;
import android.net.Uri;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.InetAddress;
import java.net.ServerSocket;
import java.net.Socket;
import java.net.URL;
import java.util.HashMap;
import java.util.Map;

/**
 * 本地服务：页面从 APK 里读，数据走远程，抓到的存磁盘。
 *
 * 断网时页面照样打得开，看到的是上一次的数据。
 * 端口固定 127.0.0.1:8862，只有本机进程能连。
 */
public class LocalServer {

    public static final int PORT = 8862;
    private static final String REMOTE = ServerConfig.BASE_URL;

    // 必须是静态字段：局部变量交出去以后没人持有，随时可能被回收
    private static ServerSocket server;
    private static AssetManager assets;
    private static File cacheDir;
    private static volatile boolean running;

    public static boolean start(Context ctx) {
        assets = ctx.getAssets();
        cacheDir = new File(ctx.getCacheDir(), "fishbook");
        if (!cacheDir.exists() && !cacheDir.mkdirs()) return false;
        try {
            server = new ServerSocket(PORT, 30, InetAddress.getByName("127.0.0.1"));
            running = true;
            Thread t = new Thread(new Runnable() {
                public void run() { loop(); }
            });
            t.setDaemon(true);
            t.start();
            return true;
        } catch (Exception e) {
            return false;
        }
    }

    private static void loop() {
        while (running) {
            Socket s = null;
            try {
                s = server.accept();
                final Socket sock = s;
                Thread t = new Thread(new Runnable() {
                    public void run() {
                        try { handle(sock); }
                        catch (Exception e) { }
                        finally { try { sock.close(); } catch (Exception e) { } }
                    }
                });
                t.setDaemon(true);
                t.start();
            } catch (Exception e) {
                if (!running) return;
                try { Thread.sleep(20); } catch (InterruptedException ie) { return; }
            }
        }
    }

    private static void handle(Socket s) throws Exception {
        // 逐字节解析请求头，必须带缓冲，否则每个字节一次系统调用
        InputStream in = new java.io.BufferedInputStream(s.getInputStream(), 8192);
        ByteArrayOutputStream head = new ByteArrayOutputStream();
        Map<String, String> hdrs = new HashMap<String, String>();
        String method = null, raw = null;
        int state = 0;
        StringBuilder cur = new StringBuilder();
        int b;
        // 逐字节读请求行和头，直到空行
        while ((b = in.read()) >= 0) {
            if (b == '\n') {
                String line = cur.toString();
                if (line.endsWith("\r")) line = line.substring(0, line.length() - 1);
                cur.setLength(0);
                if (state == 0) {
                    String[] p = line.split(" ");
                    if (p.length < 2) return;
                    method = p[0];
                    raw = p[1];
                    state = 1;
                } else if (line.length() == 0) {
                    break;
                } else {
                    int i = line.indexOf(':');
                    if (i > 0) hdrs.put(line.substring(0, i).trim().toLowerCase(),
                                        line.substring(i + 1).trim());
                }
            } else {
                cur.append((char) b);
            }
        }
        if (method == null || raw == null) return;

        byte[] body = new byte[0];
        String cl = hdrs.get("content-length");
        if (cl != null) {
            int n;
            try { n = Integer.parseInt(cl); } catch (Exception e) { n = 0; }
            if (n > 0 && n <= 25165824) {
                body = new byte[n];
                int off = 0;
                while (off < n) {
                    int k = in.read(body, off, n - off);
                    if (k <= 0) break;
                    off += k;
                }
            }
        }

        if (raw.startsWith("/api/") || raw.startsWith("/img/") || raw.startsWith("/physio/")) {
            proxy(s, method, raw, body, hdrs.get("content-type"));
        } else {
            staticFile(s, raw, hdrs.get("range"));
        }
    }

    private static void proxy(Socket s, String method, String path, byte[] body, String ctype) throws Exception {
        try {
            HttpURLConnection c = (HttpURLConnection) new URL(REMOTE + path.substring(1)).openConnection();
            c.setRequestMethod(method);
            c.setConnectTimeout(4000);
            boolean isModel = "GET".equals(method) && path.startsWith("/physio/model/");
            boolean isChat = path.startsWith("/api/chat");
            c.setReadTimeout(isChat ? 180000 : (isModel ? 60000 : 8000));
            c.setInstanceFollowRedirects(true);
            if (body.length > 0) {
                c.setDoOutput(true);
                if (ctype != null) c.setRequestProperty("Content-Type", ctype);
                OutputStream o = c.getOutputStream();
                o.write(body);
                o.flush();
                o.close();
            }
            int code = c.getResponseCode();
            InputStream is = code >= 400 ? c.getErrorStream() : c.getInputStream();
            if (code == 200 && (isModel || path.startsWith("/api/chat/stream")) && is != null) {
                try (InputStream stream = is) {
                    OutputStream out = s.getOutputStream();
                    out.write(("HTTP/1.1 200 OK\r\nContent-Type: " + c.getContentType()
                            + "\r\nCache-Control: " + (isModel ? "public, max-age=86400" : "no-store")
                            + "\r\nConnection: close\r\n\r\n").getBytes("UTF-8"));
                    out.flush();
                    byte[] buffer = new byte[8192];
                    int count;
                    while ((count = stream.read(buffer)) >= 0) {
                        out.write(buffer, 0, count);
                        out.flush();
                    }
                } finally { c.disconnect(); }
                return;
            }
            ByteArrayOutputStream bo = new ByteArrayOutputStream();
            if (is != null) {
                byte[] buf = new byte[8192];
                int k;
                while ((k = is.read(buf)) > 0) bo.write(buf, 0, k);
                is.close();
            }
            byte[] data = bo.toByteArray();
            String ct = c.getContentType();
            if (code == 200 && "GET".equals(method) && path.startsWith("/api/")) save(path, data);
            // 服务器 5xx（nginx 还活着、后端挂了会返 502）也要用缓存顶上，
            // 不能把 502 直接甩给前端。
            if (code >= 500 && "GET".equals(method)) {
                byte[] cached = "GET".equals(method) ? load(path) : null;
                if (cached != null) {
                    write(s, 200, guess(path), cached, "cache");
                    return;
                }
            }
            write(s, code, ct, data, "live");
        } catch (Exception e) {
            byte[] cached = "GET".equals(method) ? load(path) : null;
            if (cached != null) {
                write(s, 200, guess(path), cached, "cache");
            } else {
                write(s, 503, "application/json; charset=utf-8",
                      "{\"offline\":true}".getBytes("UTF-8"), "none");
            }
        }
    }

    private static void staticFile(Socket s, String path, String range) throws Exception {
        String name = path.startsWith("/") ? path.substring(1) : path;
        int q = name.indexOf('?');
        if (q >= 0) name = name.substring(0, q);
        name = Uri.decode(name);
        if (name.length() == 0) name = "index.html";
        if (name.contains("..")) {
            write(s, 404, "text/plain; charset=utf-8", "404".getBytes("UTF-8"), "");
            return;
        }
        InputStream asset;
        try { asset = assets.open(name, AssetManager.ACCESS_STREAMING); }
        catch (java.io.IOException e) {
            write(s, 404, "text/plain; charset=utf-8", "404".getBytes("UTF-8"), "");
            return;
        }
        try (InputStream input = asset) {
            long length = input.available();
            long start = 0;
            long end = length - 1;
            boolean media = name.endsWith(".webm");
            boolean partial = media && range != null && range.startsWith("bytes=");
            OutputStream out = s.getOutputStream();
            if (partial) {
                String[] parts = range.substring(6).split("-", -1);
                try {
                    if (parts.length != 2) throw new NumberFormatException();
                    if (parts[0].isEmpty()) {
                        long suffix = Long.parseLong(parts[1]);
                        if (suffix <= 0) throw new NumberFormatException();
                        start = Math.max(0, length - suffix);
                    } else {
                        start = Long.parseLong(parts[0]);
                        if (!parts[1].isEmpty()) end = Math.min(end, Long.parseLong(parts[1]));
                    }
                } catch (NumberFormatException e) { start = length; }
                if (start < 0 || start > end) {
                    out.write(("HTTP/1.1 416 Range Not Satisfiable\r\nContent-Range: bytes */" + length
                            + "\r\nContent-Length: 0\r\nConnection: close\r\n\r\n").getBytes("UTF-8"));
                    return;
                }
                long skipped = 0;
                while (skipped < start) {
                    long step = input.skip(start - skipped);
                    if (step == 0) {
                        if (input.read() < 0) return;
                        step = 1;
                    }
                    skipped += step;
                }
            }
            long remaining = end - start + 1;
            String headers = (partial ? "HTTP/1.1 206 Partial Content" : "HTTP/1.1 200 OK")
                    + "\r\nContent-Type: " + mime(name)
                    + "\r\nContent-Length: " + remaining
                    + "\r\nCache-Control: " + (name.startsWith("stage-assets/model/") && !name.endsWith(".json")
                            ? "public, max-age=86400" : "no-store")
                    + (media ? "\r\nAccept-Ranges: bytes" : "")
                    + (partial ? "\r\nContent-Range: bytes " + start + "-" + end + "/" + length : "")
                    + "\r\nConnection: close\r\n\r\n";
            out.write(headers.getBytes("UTF-8"));
            byte[] buffer = new byte[65536];
            while (remaining > 0) {
                int count = input.read(buffer, 0, (int) Math.min(remaining, buffer.length));
                if (count < 0) break;
                out.write(buffer, 0, count);
                remaining -= count;
            }
        }
    }

    private static void write(Socket s, int code, String ct, byte[] data, String src) throws Exception {
        if (ct == null || ct.length() == 0) ct = "application/octet-stream";
        String reason = "OK";
        if (code == 404) reason = "Not Found";
        else if (code == 503) reason = "Service Unavailable";
        else if (code == 500) reason = "Internal Server Error";
        else if (code >= 400) reason = "Error";
        StringBuilder h = new StringBuilder();
        h.append("HTTP/1.1 ").append(code).append(' ').append(reason).append("\r\n");
        h.append("Content-Type: ").append(ct).append("\r\n");
        h.append("Content-Length: ").append(data.length).append("\r\n");
        h.append("Cache-Control: no-store\r\n");
        if (src.length() > 0) h.append("X-Source: ").append(src).append("\r\n");
        h.append("Connection: close\r\n\r\n");
        OutputStream o = s.getOutputStream();
        o.write(h.toString().getBytes("UTF-8"));
        o.write(data);
        o.flush();
    }

    private static String key(String path) {
        return path.replaceAll("[^A-Za-z0-9._-]", "_");
    }

    private static void save(String path, byte[] d) {
        try {
            FileOutputStream f = new FileOutputStream(new File(cacheDir, key(path)));
            f.write(d);
            f.flush();
            f.close();
        } catch (Exception e) { }
    }

    private static byte[] load(String path) {
        try {
            File f = new File(cacheDir, key(path));
            if (!f.exists()) return null;
            byte[] out = new byte[(int) f.length()];
            FileInputStream in = new FileInputStream(f);
            int off = 0;
            while (off < out.length) {
                int k = in.read(out, off, out.length - off);
                if (k <= 0) break;
                off += k;
            }
            in.close();
            return out;
        } catch (Exception e) {
            return null;
        }
    }

    private static String guess(String p) {
        String s = p.toLowerCase();
        if (s.contains(".mjs") || s.contains(".js")) return "text/javascript; charset=utf-8";
        if (s.contains(".css")) return "text/css; charset=utf-8";
        if (s.contains(".png")) return "image/png";
        if (s.contains(".jpg") || s.contains(".jpeg")) return "image/jpeg";
        if (s.contains(".webp")) return "image/webp";
        return "application/json; charset=utf-8";
    }

    private static String mime(String n) {
        String s = n.toLowerCase();
        if (s.endsWith(".html")) return "text/html; charset=utf-8";
        if (s.endsWith(".css")) return "text/css; charset=utf-8";
        if (s.endsWith(".js") || s.endsWith(".mjs")) return "text/javascript; charset=utf-8";
        if (s.endsWith(".json")) return "application/json; charset=utf-8";
        if (s.endsWith(".webm")) return "video/webm";
        if (s.endsWith(".webmanifest")) return "application/manifest+json; charset=utf-8";
        if (s.endsWith(".png")) return "image/png";
        if (s.endsWith(".jpg") || s.endsWith(".jpeg")) return "image/jpeg";
        if (s.endsWith(".webp")) return "image/webp";
        return "application/octet-stream";
    }
}
