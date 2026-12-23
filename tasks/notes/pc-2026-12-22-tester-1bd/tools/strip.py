"""strip.py <fr tag> <from> <to> <n>: n frames between two times on a sheet"""
import sys,os; from PIL import Image,ImageDraw
t,a,b,n=sys.argv[1],float(sys.argv[2]),float(sys.argv[3]),int(sys.argv[4]); d="../fr/"+t
F=[f for f in sorted(os.listdir(d)) if a<=float(f[:-4])<=b]; F=[F[i*len(F)//n] for i in range(min(n,len(F)))]
s=Image.new("RGB",(3*484,((len(F)+2)//3)*274))
for i,f in enumerate(F):
    im=Image.open(d+"/"+f).resize((480,270)); ImageDraw.Draw(im).text((4,4),f,fill=(0,255,0)); s.paste(im,(i%3*484,i//3*274))
s.save("../shots/%s_strip.jpg"%t,quality=85)
