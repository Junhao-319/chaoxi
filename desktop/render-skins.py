import cv2 as c,numpy as np,json
from pathlib import Path
from PIL import Image
import subprocess,tempfile
web=Path(__file__).resolve().parents[1]/'web'
with tempfile.TemporaryDirectory() as tmp:
 mesh=Path(tmp)/'meshes.json'
 subprocess.run(['node',Path(__file__).with_name('skin-mesh.cjs'),mesh],check=True)
 m=json.loads(mesh.read_text('utf8'))
W,H=1080,1440
maps={}
for l in m:
 if not l['xy'] or not l['tri']:continue
 xy=np.array(l['xy']).reshape(-1,2)*[780,-780]+[540,708]
 uv=np.array(l['uv']).reshape(-1,2)*[1,-1]+[0,1]
 x,y=np.maximum(0,np.floor(xy.min(0)).astype(int))
 X,Y=np.minimum([W,H],np.ceil(xy.max(0)).astype(int)+1)
 if X<=x or Y<=y:continue
 grid=np.full((Y-y,X-x,2),-1,np.float32)
 for ids in np.array(l['tri']).reshape(-1,3):
  v=xy[ids]-[x,y]
  aa,bb=np.maximum(0,np.ceil(v.min(0)).astype(int))
  A,B=np.minimum([X-x,Y-y],np.floor(v.max(0)).astype(int)+1)
  if A<=aa or B<=bb:continue
  try:inv=np.linalg.inv(np.c_[v,np.ones(3)])
  except:continue
  j,k=np.mgrid[bb:B,aa:A]
  bary=np.stack((k,j,np.ones_like(k)),2)@inv
  incl=bary.min(2)>=-1e-6
  grid[bb:B,aa:A][incl]=bary[incl]@uv[ids]
 maps[l['i']]=(np.s_[y:Y,x:X],grid)
base=web/'stage-assets/model/deepseek/大肥鱼.2048'
orig=[np.array(Image.open(base/f'texture_0{i}.webp').convert('RGBA')) for i in range(5)]
for key in json.load(open(web/'outfit-manifest.json',encoding='utf8'))['outfits']:
 folder=(web/'outfits/skins')/key
 tex=orig.copy()
 for i in [1,2]:
  path=folder/f'texture_0{i}.webp'
  if path.exists():
   ov=np.array(Image.open(path).convert('RGBA'))[:,:orig[i].shape[1]]
   tex[i]=orig[i].copy()
   sel=ov[:,:,3]>0
   tex[i][sel,:3]=ov[sel,:3]
 canvas=np.zeros((H,W,4),np.float32)
 def sample(i):
  sl,g=maps[i];t=tex[m[i]['t']]
  return sl,c.remap(t,g*np.float32(t.shape[1::-1])-.5,None,c.INTER_LINEAR).astype(np.float32)/255
 for l in sorted(m,key=lambda l:l['z']):
  if l['a']<.001 or l['i'] not in maps:continue
  sl,col=sample(l['i']);alpha=col[:,:,3:]*l['a'];src=col[:,:,:3]
  if l['mask']:
   mask=np.zeros((H,W),np.float32)
   for i in l['mask']:
    if i in maps:
     s,v=sample(i);mask[s]+=v[:,:,3]*(1-mask[s])
   alpha*=(1-mask[sl] if l['f']&8 else mask[sl])[:,:,None]
  dst=canvas[sl];rgb=dst[:,:,:3]
  if l['f']&1:rgb+=src*alpha
  elif l['f']&2:rgb*=1-alpha+src*alpha
  else:
   rgb+=alpha*(src-rgb)
   dst[:,:,3:]+=alpha*(1-dst[:,:,3:])
 canvas[:,:,:3]/=np.maximum(.0001,canvas[:,:,3:])
 im=Image.fromarray((canvas.clip(0,1)*255).astype('uint8')).resize((540,720),Image.Resampling.LANCZOS)
 if key=='xyw-outfit-50':reference=np.array(im)
 diff=np.any(np.array(im)!=reference,axis=2)
 assert not diff[:180].any() and not diff[490:].any()
 if key!='xyw-outfit-50':assert diff.sum()>8000
 im.save(folder/'portrait.webp',lossless=True)
 print(key,flush=True)
