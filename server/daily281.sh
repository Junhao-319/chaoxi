set -eu
cd /opt/fishbook
stage=/opt/astrbot/.tide281-flash
echo 'c2699576264dc2a8f76bbd723e6df918c99e83954c0d3cd4fddd41d46f1d0cd7  chat_bridge.py' | sha256sum -c -
PYTHONPATH=/opt/fishbook python3 -B "$stage/test_daily.py"
cp -p chat_bridge.py "$stage/original/pre-daily.py"
trap 'cp -p "$stage/original/pre-daily.py" chat_bridge.py; systemctl restart fishbook.service' EXIT
install -m644 "$stage/chat_bridge.py" chat_bridge.py.next
mv chat_bridge.py.next chat_bridge.py
systemctl restart fishbook.service
sleep 2
systemctl is-active fishbook.service
python3 -B -c "import urllib.request,json;assert json.load(urllib.request.urlopen('http://127.0.0.1:8860/api/chat/history?n=1',timeout=8))['ok']"
trap - EXIT
