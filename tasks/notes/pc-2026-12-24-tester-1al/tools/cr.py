"""cr.py out w name:x0,y0,x1,y1 ... : crops of full grabs (name_f.png) under each other"""
import sys
from PIL import Image
w=int(sys.argv[2]); a=[]
for s in sys.argv[3:]:
    n,_,c=s.partition(":"); i=Image.open("../shots/%s_f.png"%n)
    if c: i=i.crop([int(x) for x in c.split(",")])
    if i.width>w: i=i.resize((w,i.height*w//i.width))
    a.append(i)
o=Image.new("RGB",(max(i.width for i in a),sum(i.height+4 for i in a)),(200,0,0)); y=0
for i in a: o.paste(i,(0,y)); y+=i.height+4
o.save("../shots/%s.jpg"%sys.argv[1],quality=88)
