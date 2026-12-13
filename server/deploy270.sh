#!/bin/bash
set -eu
stage=$1
cd /opt/fishbook
plugin=/opt/astrbot/data/plugins/astrbot_plugin_fishgirl_brain
echo "452ffb36bbbf4410d71f89a8e4b35c773d342c97ce794f7844467c803499ef6e  chat_bridge.py
adb1e9e9495a24de9b65c8cf322035c864dfdffc75457b90c1d78daa1ceb5980  dialogue.py
10a7616ddb611e7fcabd0b4d878f70d927ba56e3bcb7da2eb346181b4e8527aa  server.py
a2ca3d68ddf948eb6b0e60924510580739e81fc308ce6b4d17fe25831fcf2e11  $plugin/main.py" | sha256sum -c -
test ! -e tide_stage.py
test ! -e "$plugin/tide_stage.py"
mkdir -m700 "$stage/original"
cp -p chat_bridge.py dialogue.py server.py "$plugin/main.py" "$stage/original/"
python3 -m py_compile "$stage"/*.py
PYTHONPATH=/opt/fishbook python3 -B "$stage/test_tide_stage.py"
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
  cp -p "$stage/original/"{server,dialogue,chat_bridge}.py .
  if test -e "$plugin/tide_stage.py"; then mv "$plugin/tide_stage.py" "$stage/failed-plugin.py"; fi
  if test -e tide_stage.py; then mv tide_stage.py "$stage/failed-stage.py"; fi
  systemctl restart fishbook.service
  python3 -B "$stage/reload.py" rollback
}
trap rollback EXIT
for file in tide_stage.py main.py; do install -m644 "$stage/$file" "$plugin/$file.next"; mv "$plugin/$file.next" "$plugin/$file"; done
python3 -B "$stage/reload.py" reload
for file in tide_stage.py dialogue.py chat_bridge.py server.py; do install -m644 "$stage/$file" "$file.next"; mv "$file.next" "$file"; done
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
