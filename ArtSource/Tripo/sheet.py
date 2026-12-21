# 미리보기 모음 만들기: python sheet.py 출력.png 폴더...
import sys,os,glob
from PIL import Image,ImageDraw,ImageFont
out,ds=sys.argv[1],sorted((d for p in sys.argv[2:] for d in glob.glob(p)),key=os.path.getmtime)
W=400;c=5;r=-(-len(ds)//c);m=Image.new('RGB',(W*c,(W+36)*r),'#d9d4cc');f=ImageFont.truetype('malgun.ttf',20);D=ImageDraw.Draw(m)
for i,d in enumerate(ds):
    a=Image.open(d+'/preview.png').convert('RGBA').resize((W-8,W-8));b=Image.new('RGBA',a.size,'#6f6a66');b.alpha_composite(a)
    x,y=i%c*W,i//c*(W+36);m.paste(b.convert('RGB'),(x+4,y+4));D.text((x+10,y+W+2),os.path.basename(d).rsplit('-',1)[0],fill='#222',font=f)
m.save(out)
