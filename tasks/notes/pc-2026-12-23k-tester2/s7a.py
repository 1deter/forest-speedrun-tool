import sys,json; from lib import *
F="static:ForestOverlay.Game.FrameTimer"; SPENT="call static:ForestOverlay.Game.SceneWatch Spent"
class Rec:
    """samples: (label, kind, time) with a list of what is drawn and a picture, in the run and in the replay"""
    def __init__(s,S,out): s.S=S; s.T=S.T; s.f=S.f; s.at=[]
    def do(s,*l,quiet=False,timeout=60):
        r=G.run(*l,errors_ok=True,timeout=timeout)
        for b in r:
            v=b.error or said(b)
            if (b.error or "FAIL" in v) and not quiet: print("     !",b.cmd[-90:],v[:160],flush=True)
        return r
    def look(s,label,x,z,rad,shot=True,after=0):
        f=s.f/("%s.run.txt"%label); L=["wait %s"%after] if after else []
        # clock on both sides: how far the list can be off in time
        L+=[s.T.clock(),probe("Drawn",x,z,rad,f),s.T.clock()]+(["shot run_"+label] if shot else [])
        r=s.do(*L); c=[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if b.cmd.startswith("get ")]
        s.at.append((label,x,z,rad,c,shot))
    def burst(s,label,x,z,rad,pre,n=4,gap=.05,shot=True):
        L=list(pre)
        for k in range(n): L+=["wait %s"%gap,s.T.clock(),probe("Drawn",x,z,rad,s.f/("%s%d.run.txt"%(label,k+1)))]+(["shot run_%s%d"%(label,k+1)] if shot else [])
        r=s.do(*L); c=[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if b.cmd.startswith("get ") and "Elapsed" in b.cmd]
        for k in range(n): s.at.append(("%s%d"%(label,k+1),x,z,rad,[c[k],c[k]],shot))
    def begin(s):
        T=s.T; s.do("tab close","select "+ab.SPOT,"go "+ab.SPOT,"wait 2",SPENT,"tp %.2f %.2f %.2f 0"%T.start,"wait 0.5"); st=G.get(P,s.S.M+"._timer.Status"); assert st=="running",st
    def finish(s):
        print("  recorder:",said(s.do(SPENT)[0]),flush=True); m=t.log.mark(); s.do("tp %.2f %.2f %.2f 0"%s.T.end,"wait 0.5"); print("  finished in",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1))
        shots(s.f,["run_"+a[0] for a in s.at if a[5]])
        (s.f/"at.json").write_text(json.dumps(s.at))
        s.do(probe("Stand",s.T.centre[0],s.T.centre[1],0),"wait 2","call %s %s.ToggleReplayCamera"%(P,s.S.M),"wait 3")
        s.c=s.S.M+"._clock"; assert G.get(P,s.S.M+"._camOn")=="True"
        print("  replay length",G.get(P,s.c+".Duration"),flush=True); s.do("set %s %s._camView FirstPerson"%(P,s.S.M))
    def replay(s,tag="rep",order=1):
        for (label,x,z,rad,c,shot) in s.at[::order]:
            s.do("set %s %s.Paused true"%(P,s.c),"set %s %s._camSnap true"%(P,s.S.M),"set %s %s.T %.4f"%(P,s.c,c[0]+.004),"wait 0.8",probe("Drawn",x,z,rad,s.f/("%s.%s.txt"%(label,tag))),*(["shot %s_%s"%(tag,label),"wait 0.15"] if shot else []))
        shots(s.f,["%s_%s"%(tag,a[0]) for a in s.at if a[5]])
        for (label,x,z,rad,c,shot) in s.at:
            a,b=[ab.things((s.f/("%s.%s.txt"%(label,w))).read_text(encoding="utf-8")) for w in("run",tag)]
            d=ab.differences(a,b); print("  %-6s%-18s t %7.2f run %4d replay %4d: %s"%(tag,label,c[1],len(a),len(b),ab.line_of(d)[:330] or "same"),flush=True)
    def sheet(s,tag="rep",w=640):
        from PIL import Image,ImageDraw
        n=[a[0] for a in s.at if a[5]]; h=w*9//16
        for k in range(0,len(n),6):
            m=n[k:k+6]; o=Image.new("RGB",(2*w,len(m)*h))
            for i,q in enumerate(m):
                for j,p in enumerate(("run",tag)):
                    im=Image.open(s.f/("%s_%s.png"%(p,q))).convert("RGB").resize((w,h)); ImageDraw.Draw(im).text((8,6),p+" "+q,fill="yellow",stroke_width=2,stroke_fill="black"); o.paste(im,(j*w,i*h))
            o.save(s.f/("sheet_%s_%d.jpg"%(tag,k//6)),quality=80); print("  sheet",s.f/("sheet_%s_%d.jpg"%(tag,k//6)))
def make(R,n):
    T=R.T; x,z=T.plots[n]; w=T.width[n]
    R.do(probe("Stand",x,z-4,0),"wait 0.8",probe("Make",n),"wait 0.6",probe("Aim",x,z,4),"wait 0.2",probe("Place"),probe("Stand",x,z-w/2-5,0),"wait 0.8",probe("Build",x,z,max(9.0,w/2+3)),"wait 1",probe("Away"),quiet=n=="none")
    return x,z,w
