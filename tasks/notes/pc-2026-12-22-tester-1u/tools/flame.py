"""flame.py <tag> [lag]: when the picture goes bright / dark (left half mean), from the grabs"""
import sys,os
from PIL import Image,ImageStat
d=os.path.join("..","fr",sys.argv[1]); on=None; o=[]
for f in sorted(os.listdir(d)):
    m=ImageStat.Stat(Image.open(os.path.join(d,f)).convert("L").crop((0,60,480,400))).mean[0]; b=m>28
    if b!=on: o.append("%s %s (%.0f)"%(f[:-4],"ON" if b else "off",m)); on=b
print(sys.argv[1],len(os.listdir(d)),o)
