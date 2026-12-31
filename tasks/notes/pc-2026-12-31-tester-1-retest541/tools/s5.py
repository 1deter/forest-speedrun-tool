exec(open("C:/ForestCopies/t145/tools/A.py").read())
M="static:ForestOverlay.Modules.OptionMenusModule"
exec(open("C:/ForestCopies/t145/out/s3.py").read().split("clk(1300")[0].split("Module\"\n",1)[1])
g.run("set %s NameSize 11"%M,"set %s NameBold true"%M)
ims=[]
def tryit(n,*l):
    a=g.run(*l,"get %s NameWhite"%M,"wait 0.2",errors_ok=True); show(n,[str(q.error) for q in a if q.error],last(a[-2]))
    p=cap("z"+n,(95,470,400,770)); im=Image.open(p).convert("RGB"); show("   SEP",meas(im,592)); ims.append(im.crop((95,470,400,770)))
for v in (.955,.88,.8): tryit(str(v),*["set %s NameWhite.%s %s"%(M,c,v) for c in "rgb"])
s=Image.new("RGB",(3*620,600),(200,0,200))
for i,m in enumerate(ims): s.paste(m.resize((610,600),Image.LANCZOS),(i*620,0))
s.save("C:/ForestCopies/t145/out/dims.jpg",quality=92)
