"""aw.py <tag> <suf> [first]: WATCH at the shots, bar given 6 s to go away first; RUN over REPLAY sheets"""
from wk import *
tag,suf=sys.argv[1:3]
j=json.load(open("../out/%s.json"%tag)); T=j["T"]; pos=os.path.getsize(quick.LOG)
near=["tp 645 95.6 -700 180 0","wait 1"]
q(["select "+S,"restart "+S,"waitidle 20","wait .3"]+near)
print(ask("~Rep Watch %s %s"%(j["f"].replace("\\","/"),j["spot"]))[:200]); q(["~Rep At %.3f FirstPerson 1"%T[0][0],"wait 7"])
q(sum([["~Rep At %.3f FirstPerson 1"%t,"wait .6","shot %s_%s%d"%(tag,suf,k),"wait .05"] for k,(t,_) in enumerate(T)],[]),100)
if len(sys.argv)<4: say(["~Rep Stop","wait .5"])
log(pos,r"xception|\[Error|\[Warn|not shown|Replay (world|parts|buildings|cards)",330)
def big(ks,out,w=640,cols=3):
    h=w*9//16; n=len(ks); o=Image.new("RGB",(cols*w,-(-n//cols)*2*h))
    for i,k in enumerate(ks):
        for c,p in enumerate(("l",suf)):
            m=Image.open(BR+"\\%s_%s%d.png"%(tag,p,k)).convert("RGB").resize((w,h)); ImageDraw.Draw(m).text((6,h-16),("RUN " if c==0 else "REPLAY ")+"%.1f %s"%tuple(T[k]),fill="yellow",stroke_width=2,stroke_fill="black"); o.paste(m,(i%cols*w,(i//cols*2+c)*h))
    o.save("../out/%s.jpg"%out,quality=84); print(out,o.size)
N_=len(T); step=6
for a in range(0,N_,step): big(list(range(a,min(N_,a+step))),"%s_%s_%d"%(tag,suf,a//step))
