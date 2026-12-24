from r6 import *
from PIL import Image
def crop(names,out,box,c=3,k=1.0):
    ims=[Image.open(O+"/%s.png"%n).convert("RGB").crop(box) for n in names]; w,h=int(ims[0].width*k),int(ims[0].height*k); o=Image.new("RGB",(c*w,-(-len(ims)//c)*h))
    from PIL import ImageDraw
    for i,(n,im) in enumerate(zip(names,ims)): im=im.resize((w,h)); ImageDraw.Draw(im).text((4,h-13),n,fill="yellow"); o.paste(im,((i%c)*w,(i//c)*h))
    o.save(O+"/"+out,quality=85)
CARD=(600,120,1320,880); TIM=(1440,20,1920,520)
if __name__=="__main__":
    p=A0[0]
    if p=="make": make()
    if p=="a":     # no checkpoints: first, better, slower, Delta off
        for n,st in (("a1",1.0),("a2",0),("a3",1.6)): ride("r6a",st); R("shot "+n)
        R("setting edit.results.col1 off","wait .3","shot a4","setting edit.results.col1 on"); n=["a1","a2","a3","a4"]; shot(*n); crop(n,"a.jpg",CARD,2,.8)
    if p=="b":     # five splits: first, best, slower, abort
        for n,st in (("b1",1.0),("b2",0),("b3",1.6)): ride("r6b",st); R("shot "+n)
        ride("r6b",abort=True); R("shot b4t","call %s %s.AbortRun"%(P,M),"wait .3","shot b5t"); print([b.error for b in R("wait .1")]); n=["b1","b2","b3"]; shot(*n,"b4t","b5t"); crop(n,"b.jpg",CARD,3,.8); crop(["b4t","b5t"],"bt.jpg",TIM,2)
    if p=="c":
        for n,st in (("c1",.6),("c2",0)): ride("r6c",st); R("shot "+n)
        R("restart r6c","waitidle 10","wait .3","axis Vertical 1 1.2","wait 1.4","shot c3t"); n=["c1","c2"]; shot(*n,"c3t"); crop(n,"c.jpg",CARD,2); crop(["c3t"],"ct.jpg",TIM,1)
