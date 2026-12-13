set -eu
cd /opt/fishbook
stage=$1
backup=$stage/original
mkdir -m 700 "$backup"
echo '3f48531ae933ac48ccd280ca0e3b2281a307b7092e2ede0e7847bdb4593be61a  server.py
36bb8a9234d2ff66e8386f25f259290d8c9d38b2faef61e3c995024da2332ecb  chat_bridge.py' | sha256sum -c -
files="daily_wardrobe.py dialogue.py continuity.py chat_bridge.py server.py"
for f in $files; do
  if test -e "$f"; then cp -p "$f" "$backup/$f"; fi
  python3 -m py_compile "$stage/$f"
done
rollback(){
  for f in $files; do
    if test -f "$backup/$f"; then cp -p "$backup/$f" "$f"; else mv "$f" "$stage/$f.failed"; fi
  done
  systemctl restart fishbook.service
}
trap rollback EXIT
for f in $files; do install -m 644 "$stage/$f" "$f.next2517"; mv "$f.next2517" "$f"; done
systemctl restart fishbook.service
sleep 2
systemctl is-active fishbook.service
python3 - <<'PY'
import urllib.request,json,chat_bridge as cb,continuity,life_panel,time
def read(k):
    with urllib.request.urlopen('http://127.0.0.1:8860/api/'+k,timeout=10) as r:return json.load(r)
w=read('wardrobe')
o=read('overview')
n=read('life')['now']
assert w['current']['name']==o['wardrobe']['name']==cb.today_outfit()['name']
assert cb.outfit_line() and n.get('ts')
print('shared outfit',w['current']['day'],w['current']['source'],len(w['history']))
print('recent samples',len(continuity.recent(life_panel.DB,time.time())))
print('scene',bool(cb.scene_line(n)),'body',bool(cb.body_line(n)))
assert '这轮怎么接' in cb.compose_turn('今天好累','','')
PY
trap - EXIT
echo "backup: $backup"
