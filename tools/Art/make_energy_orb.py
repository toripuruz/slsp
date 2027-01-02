# エネルギーの玉(下地、回る赤と青、つや)と、アイコンの縁取りを作る。引数: 画像フォルダ(images/charui)
import sys,os
import numpy as np
from PIL import Image
out=sys.argv[1];N=256;S=4;n=N*S
y,x=np.mgrid[0:n,0:n];x=(x+.5)/n*2-1;y=(y+.5)/n*2-1;r=np.hypot(x,y)
def rgb(h):return np.array([int(h[i:i+2],16) for i in(0,2,4)],float)
def save(name,c,a,size=N):
    c=np.broadcast_to(c,(n,n,3));px=np.dstack([c*a[...,None],a*255])
    im=px.reshape(N,S,N,S,4).mean((1,3));al=np.maximum(im[...,3:]/255,1e-6)
    im=np.dstack([im[...,:3]/al,im[...,3]]).clip(0,255).round().astype('uint8')
    Image.fromarray(im,'RGBA').resize((size,size),Image.LANCZOS).save(os.path.join(out,name),optimize=True)

# 下地: 紫の玉。下ほど暗く、2段の影
base=np.where((np.hypot(x+.12,y+.18)<.66)[...,None],rgb('6d45ad'),rgb('54318c'))
base=np.where((np.hypot(x+.1,y+.15)>.86)[...,None],rgb('3b2068'),base)
base=np.where((r>.86)[...,None],rgb('f2e2c4'),base);base=np.where((r>.945)[...,None],rgb('2a1548'),base)
save('energy_base.png',base,(r<.98).astype(float))

# 追いかけ合う二つの尾。頭が太く、尾へ細くなる
col=np.zeros((n,n,3));al=np.zeros((n,n))
for turn,dark,light in((0,'c23a2c','ff8455'),(np.pi,'2f6fd0','86c8ff')):
    best=np.full((n,n),9.);hi=np.full((n,n),9.)
    for u in np.linspace(0,1,150):
        a=turn+u*2.5;ro=.5+.12*(1-u);w=.02+.2*u**1.15
        cx,cy=ro*np.cos(a),ro*np.sin(a)
        best=np.minimum(best,np.hypot(x-cx,y-cy)-w)
        hi=np.minimum(hi,np.hypot(x-cx*1.13,y-cy*1.13)-w*.5)
    m=best<0;col[m]=rgb(dark);m2=m&(hi<0);col[m2]=rgb(light);al[m]=1
save('energy_swirl.png',col,al)

# つや: 左上の三日月
g=(r<.8)&(np.hypot(x-.1,y-.13)>.8)&(x+y<-.2)
save('energy_gloss.png',rgb('ffffff'),g*.42)

# アイコンの縁取り: アイコンより少し大きい白い丸。ゲームが色を付ける
save('character_icon_outline.png',rgb('ffffff'),(r<.99).astype(float),128)
