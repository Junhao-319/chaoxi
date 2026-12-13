#!/bin/bash
set -euo pipefail
cd /opt/fishbook
stage=$1
test -d "$stage"
test ! -e "$stage/original"
test ! -e tide_memory.py
echo "875c71b517e4aee7ac285848e9dcbfed3cc492b5fd9aede2b0c103a83321d690  chat_bridge.py
1c035c19707e73afde17debaececc444c3da1263c20df70c4105acb3d0e8eeae  dialogue.py
9a7ce34936aa58462ae95edf2a4c9bdfdcab7b4324eb871af447b14f5762c99e  tide_stage.py" | sha256sum -c -
export PYTHONPATH="$stage:/opt/fishbook"
python3 -B "$stage/test_tide_memory.py"
python3 -B "$stage/test_tide_stage.py"
unset PYTHONPATH
mkdir -m700 "$stage/original"
cp -p chat_bridge.py dialogue.py "$stage/original/"
rollback(){
  cp -p "$stage/original/"*.py .
  if test -f tide_memory.py;then mv tide_memory.py "$stage/rolled-back.py";fi
  systemctl restart fishbook.service
}
trap rollback EXIT
for file in tide_memory.py dialogue.py chat_bridge.py; do
  install -m644 "$stage/$file" "$file.next"
  mv "$file.next" "$file"
done
systemctl restart fishbook.service
sleep 2
systemctl is-active fishbook.service
python3 -B - <<'PY'
import urllib.request,json,chat_bridge as cb,server
assert server.CB and cb.tide_memory
with urllib.request.urlopen('http://127.0.0.1:8860/api/chat/history?n=1',timeout=8) as resp:
    assert json.load(resp)['ok']
print('Read-only health check passed.')
PY
trap - EXIT
sha256sum chat_bridge.py dialogue.py tide_memory.py
