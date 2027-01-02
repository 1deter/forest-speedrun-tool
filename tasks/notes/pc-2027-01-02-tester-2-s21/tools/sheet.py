"""sheet.py <out.jpg> <width of one> <name part> ...: the newest hands folder's pictures, each pair of two beside each other"""
import glob,os,sys
from PIL import Image
d=max(glob.glob('tests/e2e/reports/round35-*'),key=os.path.getmtime); w=int(sys.argv[2]); h=w*9//16; n=sys.argv[3:]
s=Image.new('RGB',(w*2,h*((len(n)+1)//2)))
for i,a in enumerate(n):
    p=sorted(glob.glob(d+'/*'+a+'.png'),key=os.path.getmtime)
    s.paste(Image.open(p[-1]).convert('RGB').resize((w,h)),(i%2*w,i//2*h)) if p else print('none',a)
s.save(os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),sys.argv[1]),quality=75)
