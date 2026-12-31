exec(open("C:/ForestCopies/t144/tools/A.py").read())
p=cap("4z",(90,470,730,770)); im=Image.open(p).convert("RGB")
import collections
def box(y0,y1,x0=95,x1=440):
    c=im.crop((x0,y0,x1,y1)).convert("L"); b=c.point(lambda v:255 if v>90 else 0).getbbox(); px=[v for v in c.getdata()]
    top=max(px); return "x %d..%d y %d..%d cap height %d, brightest %d, share of lit pixels>200 %.2f, mean of lit %.0f"%(x0+b[0],x0+b[2],y0+b[1],y0+b[3],b[3]-b[1],top,sum(v>200 for v in px)/max(1,sum(v>60 for v in px)),sum(v for v in px if v>60)/max(1,sum(v>60 for v in px)))
for n,y in (("X SENSITIVITY",487),("Y SENSITIVITY",540),("SEPARATE X AND Y",592),("SENSITIVITY UNIT",645),("MOUSE DPI",697),("MOUSE SMOOTHING",753)): show(n,box(y-16,y+16))
cols=lambda y:collections.Counter(im.crop((95,y-12,440,y+12)).getdata()).most_common(4)
for n,y in (("X",487),("SEP",592),("UNIT",645),("DPI",697),("SMOOTH",753)): show(n,cols(y))
im.crop((90,470,440,770)).resize((1400,1200),Image.LANCZOS).save("C:/ForestCopies/t144/out/zoom.png")
