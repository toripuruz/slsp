# 選択画面の一枚絵から、選択ボタン、アイコン、マップの目印を切り出す。引数: 一枚絵 画像フォルダ(images/charui)
import sys,shutil,os
from PIL import Image,ImageDraw
src,out=sys.argv[1:3];im=Image.open(src).convert('RGB')
assert im.size==(1920,1080),im.size
im.save(os.path.join(out,'char_select_bg.png'),optimize=True)
sel=im.crop((945,12,1660,1068)).resize((132,195),Image.LANCZOS);sel.save(os.path.join(out,'char_select.png'))
sel.convert('L').point(lambda v:int(v*.32)).convert('RGB').save(os.path.join(out,'char_select_locked.png'))
n=512;c=im.crop((905,0,1725,820)).resize((n,n),Image.LANCZOS)
m=Image.new('L',(n,n));ImageDraw.Draw(m).ellipse((16,16,n-16,n-16),fill=255)
o=Image.new('RGBA',(n,n));o.paste(c,(0,0),m);ImageDraw.Draw(o).ellipse((16,16,n-16,n-16),outline='#f5e6cc',width=18)
o=o.resize((128,128),Image.LANCZOS)
for f in('character_icon.png','map_marker.png'):o.save(os.path.join(out,f))

# 戦闘中に「ため」の数を重ねる、二人の顔。数が読めるように少し暗くする
for f,box,rim in(('sister.png',(1390,300,1690,600),'#d8452f'),('brother.png',(975,130,1275,430),'#3f7fe0')):
    c=im.crop(box).resize((n,n),Image.LANCZOS).point(lambda v:int(v*.62))
    o=Image.new('RGBA',(n,n));o.paste(c,(0,0),m);ImageDraw.Draw(o).ellipse((16,16,n-16,n-16),outline=rim,width=26)
    o.resize((128,128),Image.LANCZOS).save(os.path.join(out,f))
