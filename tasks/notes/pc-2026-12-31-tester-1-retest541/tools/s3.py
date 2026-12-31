exec(open("C:/ForestCopies/t145/tools/A.py").read())
M="static:ForestOverlay.Modules.OptionMenusModule"
def meas(im,y,x0=95,x1=440):
    c=im.crop((x0,y-16,x1,y+16)).convert("L"); px=list(c.getdata()); b=c.point(lambda v:255 if v>90 else 0).getbbox()
    lit=[v for v in px if v>60]; w=c.width
    runs=[];
    for yy in range(b[1]+1,b[3]-1):
        s=0
        for xx in range(b[0],b[2]+1):
            v=px[yy*w+xx] if xx<w else 0
            if v>25: s+=v/244.
            elif s: runs.append(s); s=0
    runs.sort()
    return "cap %d ink/px-row %.1f thin stroke(p25) %.2f max %d mean %.0f width %d"%(b[3]-b[1],sum(px)/244./(b[3]-b[1]),runs[len(runs)//4],max(px),sum(lit)/len(lit),b[2]-b[0])
clk(1300,950,.3); ims=[]
for size,bold,wh in ((11,True,.955),(11,False,.955),(12,False,.955),(12,False,1),(12,True,.955),(13,False,.955)):
    g.run("set %s NameSize %d"%(M,size),"set %s NameBold %s"%(M,str(bold).lower()),"set %s NameWhite %s,%s,%s,1"%(M,wh,wh,wh),"wait 0.1",errors_ok=True)
    n="n%d%s%s"%(size,"b" if bold else "p",str(wh)[-1]); p=cap(n,(95,470,400,770)); im=Image.open(p).convert("RGB")
    show(n,"SEP",meas(im,592)); show("   UNIT",meas(im,645)); show("   DPI",meas(im,697)); ims.append((n,im.crop((95,470,400,770))))
show("game X",meas(im,487)); show("game SMOOTH",meas(im,753))
s=Image.new("RGB",(3*620,2*610),(200,0,200))
for i,(n,m) in enumerate(ims): s.paste(m.resize((610,600),Image.LANCZOS),(i%3*620,i//3*610))
s.save("C:/ForestCopies/t145/out/names.jpg",quality=92)
b("get %s NameWhite"%M)
