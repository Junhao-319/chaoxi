set -eu
stage=$1
cd /opt/astrbot/data/plugins/astrbot_plugin_fishgirl_brain
echo '81170a5a5315b8f95b6949c0e3d798550d673ffea252a299cf006c07bdb32e08  main.py
3dadb7cbd1d1d5ef6b3f003cb14a64ac5436dfe4ad769c7b23b2672d5a2d0b9e  catchphrase_guard.py
79982b3298daa6e815d691419e6d02f2d292b75ce4fe29b24f6cdceac9b14d34  memory_ledger.py' | sha256sum -c -
sha256sum ../../plugin_data/fishgirl_brain/{personality.json,persona.txt} > "$stage/card.sha"
mkdir "$stage/original"
files="main.py catchphrase_guard.py memory_ledger.py"
cp -p $files "$stage/original/"
python3 -B "$stage/test_natural.py" -v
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
    print(result.get('status'),str(result.get('message'))[:130])
    assert result.get('status') in ('ok','success')
    after=states()
    print('active',after.get(name),'unchanged',json.loads(path.read_text())==after)
    assert after[name]
PY
python3 -B "$stage/reload.py" before
rollback(){
  cp -p "$stage"/original/*.py .
  python3 -B "$stage/reload.py" rollback
}
trap rollback EXIT
for f in $files; do install -m 644 "$stage/$f" "$f.tmp-natural"; mv "$f.tmp-natural" "$f"; done
python3 -B "$stage/reload.py" reload
sha256sum -c "$stage/card.sha"
trap - EXIT
echo "$stage/original"
