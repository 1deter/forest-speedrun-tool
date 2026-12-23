"""capn.py <tag> <up> <ref..>: how much brighter each side of the two caps is than the pixel just outside / inside, from the shot (full size)"""
import sys
from PIL import Image
B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"
tag,up=sys.argv[1],int(sys.argv[2])
for r in map(int,sys.argv[3:]):
    f=1080/r; im=Image.open("%s\\%s%d.png"%(B,tag,r)).convert("L"); x0=(1920/f-640)/2
    Y0,Y1=int((458-up)*f),int((496-up)*f); X0,X1=int((x0+22)*f),int((x0+175)*f)
    # top/bottom: rows with a long bright run; sides: columns brighter than both neighbours over the cap's height
    def lit(x,y,dx,dy): p=im.getpixel((x,y)); return min(p-im.getpixel((x-dx,y-dy)),p-im.getpixel((x+dx*(1 if f<1.45 else 2),y+dy*(1 if f<1.45 else 2))))
    rows=[]
    for y in range(Y0,Y1):
        xs=[x for x in range(int((x0+28)*f)+3,int((x0+46)*f)) if lit(x,y,0,1)>18]
        if len(xs)>=.8*(int((x0+46)*f)-int((x0+28)*f)-3): rows.append(y)
    if len(rows)<2: print(tag,r,"rows",rows); continue
    t,b=rows[0],rows[-1]; cols=[]
    for x in range(X0,X1):
        n=sum(lit(x,y,1,0)>18 for y in range(t+1,b)); 
        if n>=.8*(b-t-1): cols.append(x)
    print(tag,r,"scale %.3f"%f,"rows",rows,"side columns",cols)
