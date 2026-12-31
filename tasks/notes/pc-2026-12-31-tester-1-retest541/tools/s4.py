exec(open("C:/ForestCopies/t145/tools/A.py").read())
M="static:ForestOverlay.Modules.OptionMenusModule"
def word(im,y,first):
    c=im.crop((95,y-16,440,y+16)).convert("L"); px=list(c.getdata()); w=c.width
    cols=[max(px[yy*w+x] for yy in range(32))>60 for x in range(w)]
    segs=[];s=None;gap=0
    for x,v in enumerate(cols):
        if v:
            if s is None: s=x
            e=x;gap=0
        elif s is not None:
            gap+=1
            if gap>=4: segs.append((s,e)); s=None
    ys=[yy for yy in range(32) if max(px[yy*w+x] for x in range(w))>90]
    return segs,"y",ys[0]+y-16,ys[-1]+y-16,"max",max(px)
def go(size,bold,wh):
    a=g.run("set %s NameSize %d"%(M,size),"set %s NameBold %s"%(M,str(bold).lower()),"set %s NameWhite %s,%s,%s,1"%(M,wh,wh,wh),"get %s NameWhite"%M,"wait 0.2",errors_ok=True)
    return [str(q.error) for q in a if q.error]+[last(a[3])]
for size,bold,wh in ((12,False,1.0),(12,False,0.955),(11,True,0.8),(11,True,0.955)):
    show(size,bold,wh,go(size,bold,wh)); p=cap("w%d%s%s"%(size,bold,wh)); im=Image.open(p).convert("RGB")
    show("  UNIT",word(im,645,0)); 
show("game X",word(im,487,0)); show("game Y",word(im,540,0)); show("game SMOOTHING",word(im,753,0))
show("ours DPI",word(im,697,0))
