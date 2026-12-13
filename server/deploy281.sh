#!/bin/bash
set -eu
stage=$1
cd /opt/fishbook
plugin=/opt/astrbot/data/plugins/astrbot_plugin_fishgirl_brain
echo "5d8ac832a06879963b7d8584b5648bc5123614badf436c8f445ca6d7109f98b5  chat_bridge.py
1862acd6fc03e7eff201501b1d0f154e1e8e7858e98cb2f721cb00c2fb234c75  dialogue.py
457651e1f88607f7530aa07ba8d21644267ed0392c182f383ec0667ee5853fdc  tide_memory.py
1312432192fe717984fca610003e9d4bedd4fb45c2c4ef5ca2d19492a3712a48  proactive_tick.py
562e9e705ca6b2b879023530eacc169d3a89592e69afa7d899b5d4be1286eba3  $plugin/main.py" | sha256sum -c -
test ! -e "$plugin/tide_context.py"
python3 -B - "$stage" <<'PY'
from pathlib import Path
import sys
s=Path('proactive_tick.py').read_text()
a=s.index('    if not cf.get("proactive_enabled"')
b=s.index('    try:',a)
c=s.index('    try:',b+9)
s=s[:a]+s[b:c].replace('json.dumps(_qz, ensure_ascii=False)','"saved"')+s[a:b]+s[c:]
(Path(sys.argv[1])/'proactive_tick.py').write_text(s)
PY
mkdir -m700 "$stage/original"
cp -p chat_bridge.py dialogue.py tide_memory.py proactive_tick.py "$plugin/main.py" "$stage/original/"
python3 -m py_compile "$stage"/*.py
for t in test_tide_memory test_tide_stage test_daily;do PYTHONPATH="$stage:/opt/fishbook" python3 -B "$stage/$t.py";done
cat > "$stage/reload.py" <<'PY'
import sys,json
sys.path.insert(0,'/opt/fishbook')
import chat_bridge as cb
from pathlib import Path
name='astrbot_plugin_fishgirl_brain'
path=Path(__file__).with_name('plugins.json')
def states():
    return {x['name']:x['activated'] for x in json.load(cb._req('/api/plugin/get',timeout=12))['data']}
if sys.argv[1]=='before':
    state=states()
    assert state[name]
    path.write_text(json.dumps(state))
else:
    result=json.load(cb._req('/api/plugin/reload',json.dumps(dict(name=name)).encode(),timeout=70))
    print('reload',result.get('status'))
    assert result.get('status') in ('ok','success')
    after=states()
    assert json.loads(path.read_text())==after and after[name]
    print('Active plugins unchanged')
PY
python3 -B "$stage/reload.py" before
rollback(){
  echo 'restoring previous version'
  cp -p "$stage/original/main.py" "$plugin/main.py"
  cp -p "$stage/original/"{proactive_tick,tide_memory,dialogue,chat_bridge}.py .
  if test -e "$plugin/tide_context.py"; then mv "$plugin/tide_context.py" "$stage/failed-plugin.py"; fi

  systemctl restart fishbook.service
  python3 -B "$stage/reload.py" rollback
}
trap rollback EXIT
for file in tide_context.py main.py; do install -m644 "$stage/$file" "$plugin/$file.next"; mv "$plugin/$file.next" "$plugin/$file"; done
python3 -B "$stage/reload.py" reload
for file in dialogue.py chat_bridge.py tide_memory.py proactive_tick.py; do install -m644 "$stage/$file" "$file.next"; mv "$file.next" "$file"; done
systemctl restart fishbook.service
sleep 2
systemctl is-active fishbook.service
python3 -B - <<'PY'
import urllib.request,json,chat_bridge,server
assert server.CB
with urllib.request.urlopen('http://127.0.0.1:8860/api/chat/history?n=1',timeout=8) as resp:
    assert json.load(resp)['ok']
print('Chat service online')
PY
trap - EXIT
echo "$stage/original"
