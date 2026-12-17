from pathlib import Path
from PIL import Image
from scipy import ndimage
import numpy as np,json,sys
web=Path(__file__).resolve().parents[1]/'web'
base=web/'stage-assets/model/deepseek/大肥鱼.2048'
source=Path(sys.argv[1])
psd=Image.open(source/'psd/大肥鱼公皮分享拆分.psd')
assert any('长裙' in l[0].encode('latin1').decode('gbk','ignore') for l in psd.layers)
themes=[
 ('50','经典日常','原版','253058 455487 939fce','藏蓝裙摆与金线刺绣，保留原版配色。'),
 ('01','初雪月白','霜蓝','435879 b4cde0 f9fcff','霜蓝阴影托起月白裙褶，点缀细雪。'),
 ('02','春樱微风','樱粉','692e50 d77798 ffdfdf','玫瑰粉渐浅，裙面散落五瓣樱花。'),
 ('03','海盐度假','海青','073452 098995 8fe5d7','海青色斜纹，配浅薄荷色中幅。'),
 ('04','万圣夜紫','暮紫','190f30 542484 c489e9','深紫绒面，缀以琥珀色星芒。'),
 ('05','圣诞红白','莓红','440e24 b01735 ff7672','莓红裙身搭配雪白中幅与袖口。'),
 ('06','居家格纹','暖茶','342035 905448 e5b682','茶棕织底，交叠奶油色与深咖格线。')]
file=web/'outfit-manifest.json'
manifest=dict(version=31,assetBase='outfits/',model=json.loads(file.read_text('utf8'))['model'],outfits={})
# Interior points on the 450 x 900 dress atlas and 780 x 780 arm atlas.
points={1:[(80,50),(234,120),(300,130),(360,40),(185,122),(75,240),(80,316),(230,300),(225,390),(85,521),(240,556),(355,552),(175,646),(30,700),(95,710),(30,756),(150,756),(212,761),(310,688),(358,686)],
2:[(90,120),(290,100),(130,450),(500,270),(465,390),(450,520),(320,570),(75,600)]}
for i in (1,2):
 name=f'texture_0{i}'
 a=np.array(Image.open(base/(name+'.png')).convert('RGBA'))
 high=Image.open(source/'DeepSeek/大肥鱼.4096'/(name+'.png')).convert('RGBA').resize((a.shape[1],2048))
 labels,_=ndimage.label(a[:,:,3]>0)
 picks=[labels[int(y*2048/(900 if i==1 else 780)),int(x*2048/(900 if i==1 else 780))] for x,y in points[i]]
 print(i,list(map(int,picks)),flush=True)
 assert min(picks)>0
 mask=np.isin(labels,picks)
 assert (np.array(high)[:,:,3][mask]>0).mean()>.98
 y,x=np.where(mask)
 r,g,b=a[y,x,:3].astype(float).T
 # Preserve gold thread, lace and neutral piping.
 keep=(b>r+4)&(r<185)
 x,y,r,g,b=[v[keep] for v in (x,y,r,g,b)]
 panel=labels[y,x]==picks[0] if i==1 else np.isin(labels[y,x],picks[3:])
 for t,(num,title,tag,colors,desc) in enumerate(themes):
  key='xyw-outfit-'+num
  folder=web/'outfits/skins'/key
  folder.mkdir(parents=True,exist_ok=True)
  manifest['outfits'][key]=dict(displayName=title,themeTag=tag,description=desc,accentColor='#'+colors.split()[1],portrait3x4=f'skins/{key}/portrait.webp',textures=[1,2] if t else [])
  if not t:continue
  v=(r*.24+g*.63+b*.13)
  stops=np.array([list(bytes.fromhex(c)) for c in colors.split()])
  rgb=np.stack([np.interp(v,[14,66,170],ch) for ch in stops.T],1)
  if t==5:
   rgb[panel]=np.stack([np.interp(v[panel],[12,62,176],ch) for ch in [(90,202,255),(65,182,248),(87,194,238)]],1)
  u=(x+((y//94)%2)*47)%94-47;w=y%94-47
  angle=np.arctan2(w,u);rad=np.hypot(u,w)
  if t==6:
   for z in (x,y):
    f=z%84
    rgb*=np.where(f<23,.78,1)[:,None]
    rgb+=(np.isin(f,[7,8,28,29,71])[:,None])*[51,46,35]
  elif t==3:
   rgb+=(((x+y)%68<6)|((x+y+12)%68<2))[:,None]*[21,24,22]
  else:
   motif=(rad<9+4*np.cos(5*angle)) if t==2 else (rad<14)&(rad*abs(np.sin((3 if t in (1,5) else 2)*angle))<2)
   rgb+=motif[:,None]*([100,59,9] if t==4 else [37,38,32])
  out=np.zeros((2048,2048,4),np.uint8)
  out[y,x,:3]=rgb.clip(0,255);out[y,x,3]=255
  assert not out[:,:mask.shape[1],3][~mask].any()
  Image.fromarray(out).save(folder/(name+'.webp'),lossless=True,method=4)
file.write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n','utf8')

