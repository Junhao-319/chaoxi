set -eu
cd /opt/fishbook
stage=/opt/astrbot/.tide281-flash
echo '1b651c1b5e6bdaeefdec98b79d42d07621d5148919205ab0af050d5bb70b3288  server.py
45271d8574143a91bba5c99fe7438cc12761f9ace247c88da862ff87ce0d0840  chat_bridge.py'|sha256sum -c -
for t in test_presence test_daily test_tide_memory test_tide_stage;do PYTHONPATH=/opt/fishbook python3 -B "$stage/$t.py";done
mkdir -m700 "$stage/before283"
cp -p server.py chat_bridge.py "$stage/before283/"
trap 'cp -p "$stage/before283/"*.py .; systemctl restart fishbook.service' EXIT
for f in server.py chat_bridge.py;do install -m644 "$stage/$f" "$f.next";mv "$f.next" "$f";done
systemctl restart fishbook.service
sleep 2
systemctl is-active fishbook.service
python3 -B - <<'PY'
import urllib.request,json
base='http://127.0.0.1:8860/api/chat/'
assert json.load(urllib.request.urlopen(base+'history?n=1',timeout=6))['ok']
assert json.load(urllib.request.urlopen(base+'activity',b'{"category":""}',timeout=6))['ok']
PY
trap - EXIT
