from look import *
# argv[1]: which part, so each stays short
SETS={"a":{"fire":"Fire","pit":"FireRockPit","skull":"SkullLight","stand":"FireStand"},"b":{"holder":"LogHolder","shelter":"Shelter","cabin":"LogCabin","dead":"TrapDeadfall","bed":"Bed"}}
GAPS=(.02,.05,.05,.1,.2,.4,.8,1.5)
def fast(R,label,x,z,rad,lines):
    """samples without pictures: right after the act"""
    L=list(lines)
    for k,a in enumerate(GAPS): L+=["wait %s"%a,R.T.clock(),probe("Drawn",x,z,rad,R.f/("%s_%d.run.txt"%(label,k)))]
    r=R.do(*L); c=[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if b.cmd.startswith("get ") and "Elapsed" in b.cmd]
    for k,v in enumerate(c): R.at.append(("%s_%d"%(label,k),x,z,rad,[v,v],False))
def act(R,a,kind):
    T=R.T; x,z,w=put(R,a,kind); r=max(8,w/2+4); R.do(probe("Stand",x,z-w/2-3,0),"wait .7")
    f=near("Fire2",x,z,w/2+2); 
    if f and kind not in("LogCabin",): R.do("call %s Fire2.Action_LightFire"%f[0][0],"wait 3")
    if a in("holder","bed"): R.do(probe("Use",x,z,w/2+3,R.f/(a+"0.log")),"wait .3",probe("Use",x,z,w/2+3,R.f/(a+"1.log")),"wait .5")
    if a=="shelter": R.do(probe("Use",x,z,w/2+3,R.f/(a+"0.log")),"wait .4",probe("Use",x,z,w/2+3,R.f/(a+"1.log")),"wait .5")
    R.look(a+"_before",x,z,r)
    if a=="dead": h=near("trapTrigger",x,z,r); fast(R,a,x,z,r,["call %s trapTrigger.SprungTrap"%h[0][0]]); return
    c=collapse(R,x,z,w/2+2) or collapse(R,x,z,w/2+3,"BuildingHealthChunk"); print("  ",a,"fire" if f else "",c,flush=True)
    fast(R,a,x,z,r,c)
def doubles(R,a,tag="rep"):
    for q in R.at:
        if q[0].startswith(a+"_"):
            n=[ab.things((R.f/("%s.%s.txt"%(q[0],w))).read_text(encoding="utf-8")) for w in("run",tag)]
            print("    %-12s t %.2f run %d, replay: building %d, pieces %d"%(q[0],q[4][0],len(n[0]),sum(t.root=="ForestOverlay_Building" for t in n[1]),sum(t.root=="ForestOverlay_Part" for t in n[1])))
if __name__=="__main__":
    W_=SETS[sys.argv[1]]
    with Session("s18"+sys.argv[1],sorted(set(W_.values()))) as S:
        T=S.T; T.spread(); layout(T,W_); T.spot(); R=Rec(S,None); R.begin()
        for a,k in W_.items(): 
            if a in T.plots: act(R,a,k)
        R.finish()
        for q in list(R.at): R.do("set %s %s.Paused true"%(P,R.c),"set %s %s._camSnap true"%(P,S.M),"set %s %s.T %.4f"%(P,R.c,q[4][0]+.004),"wait %s"%(.8 if "before" in q[0] else .35),probe("Drawn",q[1],q[2],q[3],R.f/("%s.rep.txt"%q[0])))
        compare(R,"rep")
        for a in W_: doubles(R,a)
        at={q[0]:q for q in R.at}
        for a in ("fire","pit","stand"):
            if a+"_before" in at: q=at[a+"_before"]; print(a,"played, lit"); tell(play(R,q[4][0]-1.5,q[1],q[2],q[3],4,.5,"lit_"+a)); sheet(R,"lit_"+a,4); print("  after the break"); tell(play(R,at[a+"_0"][4][0]-.3,q[1],q[2],q[3],12,.7,"aft_"+a,False))
        T.stop(); logs(); print(S.f)
