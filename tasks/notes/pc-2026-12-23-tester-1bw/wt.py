"""wt.py <tag> [r] ts...: WATCH the run of <tag>, first person at its shots' times (or given ts); r = restart first; sheet RUN / REPLAY"""
from R import *
import sys
def wt(tag,ts=None,rest=True,cols=4,w=400,view="FirstPerson",suf="w",stop=True,mid=()):
    j=json.load(open("../out/%s.json"%tag)); T=j["T"] if ts is None else [(float(t),"") for t in ts]; pos=os.path.getsize(quick.LOG)
    if rest: q(["select "+j["spot"],"restart "+j["spot"],"waitidle 20","wait .5"])
    print(ask("~Rep Watch %s %s"%(j["f"].replace("\\","/"),j["spot"]))[:120]); time.sleep(1.2)
    q(sum([["~Rep At %.3f %s 1"%(t,view),"wait .3","shot %s_%s%d"%(tag,suf,k),"wait .05"]+list(mid) for k,(t,_) in enumerate(T)],[]),100)
    if stop: say(["~Rep Stop","wait .8"])
    log(pos,r"xception|\[Error|\[Warn|Replay (world|parts|buildings)",260); h=w*9//16; n=len(T); rows=(n+cols-1)//cols
    o=Image.new("RGB",(cols*w,rows*2*h))
    for i,(t,nt) in enumerate(T):
        for c,p in enumerate(("l",suf)):
            f=BR+"\\%s_%s%d.png"%(tag,p,i)
            if not os.path.exists(f) or (c==0 and ts is not None): continue
            m=Image.open(f).convert("RGB").resize((w,h)); ImageDraw.Draw(m).text((5,h-14),("RUN " if c==0 else "REPLAY ")+"%d %.2f %s"%(i,t,nt),fill="yellow",stroke_width=2,stroke_fill="black"); o.paste(m,(i%cols*w,(i//cols*2+c)*h))
    o.save("../out/%s_%s.jpg"%(tag,suf),quality=80); print(o.size)
if __name__=="__main__": wt(sys.argv[1])
