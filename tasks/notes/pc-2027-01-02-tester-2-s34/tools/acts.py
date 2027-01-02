SN=b.seen; SWT="static:ForestOverlay.Game.SceneWatch"; WDR="WallDefensiveReinforcement"
def things(k=2):
    n=int(S.value(g.run("get %s Things.Count"%SWT)[0])); o=[n]
    for i in range(max(0,n-k),n): o.append([" ".join(ln("get %s Things[%d].%s"%(SWT,i,q))[0].split("=",1)[-1].split()) [:60] for q in ("Kept.Name","Ones.Count","Kept.Whole")])
    return o
def spent(): return ln("call %s Spent"%SWT)[0]
def grid(out,names,box=(.2,.15,.8,.95),w=480,cols=4):
    a=[Image.open(r.folder/(n+".png")).convert("RGB") for n in names]; a=[i.crop((int(i.width*box[0]),int(i.height*box[1]),int(i.width*box[2]),int(i.height*box[3]))) for i in a]; h=int(a[0].height*w/a[0].width)
    o=Image.new("RGB",(w*cols,h*((len(a)+cols-1)//cols))); [o.paste(i.resize((w,h),Image.LANCZOS),(k%cols*w,k//cols*h)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s34-%s.jpg"%out,quality=85); show("C:/ForestCopies/s34-%s.jpg"%out)
