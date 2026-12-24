"""25 again: a fire built in the run and one from before it, lit, captured, broken, loaded; the replay by single jumps and by playing on"""
from b23 import *
MODE=sys.argv[1]   # first: the fire is built in the run; pre: before it
with Session("b25"+MODE,["Fire"]) as S:
    T=S.T; T.spread(); layout(T,{"load":"Fire"}); T.spot(); R=Rec(S,None); x,z=T.plots["load"]
    def light(): R.do(probe("Stand",x,z-4.5,0),"wait .7"); h,p=near("Fire2",x,z,4)[0]; R.do("call %s Fire2.Action_LightFire"%h,"wait 5.5"); return h,p
    if MODE=="pre": put(R,"load","Fire")
    R.begin()
    if MODE!="pre": put(R,"load","Fire")
    h,p=light(); r=8; R.do("capture t1630c","waitidle 30","wait 1")
    if MODE=="unlit": pass
    s=dens(R,"brk",x,z,r,nearest("BuildingHealth",p,4),26); s+=dens(R,"ld",x,z,r,["restore t1630c"],26); t0=s[0][0]-.05
    R.do("wait 1"); R.finish(); print("break t %.2f"%t0); print("  run         ",line(s,p,t0))
    def jumps(tag):
        o=[]
        for i,dt in enumerate([-1,.3,.8,1.2,1.6,2,3,4,5,5.4,5.8,6.2,6.6,7,8,9]):
            f=R.f/("j%s%d.txt"%(tag,i)); R.do("set %s %s.Paused true"%(P,R.c),"set %s %s.T %.3f"%(P,R.c,t0+dt),"set %s %s._camSnap true"%(P,S.M),"wait .5",probe("Drawn",x,z,r,f)); o.append((t0+dt,ab.things(f.read_text(encoding="utf-8"))))
        return o
    for tag in("own stands",):
        print("  replay jumps",line(jumps("a"),p,t0)); q=play(R,t0-.5,x,z,r,60,.1,"on",False); print("  replay plays",line(q,p,t0)); R.do("shot b25","wait .2"); shots(R.f,["b25"])
        v=[(round(c-t0,1),len([t for t in at_(l,p) if t.mesh=="default" and "Building" in t.root])) for c,l in jumps("b")]; print("  the fire's own logs in the replay",v)
        v=[(round(c-t0,1),len([t for t in at_(l,p) if t.mesh=="default" and "FireBuilt" in t.root])) for c,l in s]; print("  in the run",v[::4])
    T.stop(); print(S.f)
