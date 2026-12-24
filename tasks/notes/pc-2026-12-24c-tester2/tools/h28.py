"""h28.py: T-1588 28 and 31. fires lit before the run, a house, a skull lamp; broken in it. Watched with the own gone, then with the own still standing"""
from b23 import *
WANT={"fire":"Fire","pit":"FireRockPit","stand":"FireStand","effS":"EffigySmall","skull":"SkullLight","cabin":"LogCabin"}; FIRES=("fire","pit","stand")
def mesh(l,p,w): return sum(t.sort=="mesh" for t in at_(l,p,w))
def world(l): return [t for t in l if "ForestOverlay" not in t.root]
def run():
  with Session("h28",sorted(set(WANT.values()))) as S:
    T=S.T; T.spread(); layout(T,WANT); x,z=T.plots["fire"]; T.gate=(x,z-12); T.spot(); keep=T.start,T.end
    R=Rec(S,None); ev=[]; P0={}
    def stand(a): x,z=T.plots[a]; w=T.width[a]; R.do(probe("Stand",x,z-w/2-3,0),"wait .7"); return x,z,max(8,w/2+4)
    for a in WANT: put(R,a,WANT[a])
    for a in FIRES: x,z,r=stand(a); h,p=near("Fire2",x,z,4)[0]; R.do("call %s Fire2.Action_LightFire"%h,"wait 1"); P0[a]=p
    x,z,r=stand("effS"); R.do(probe("Use",x,z,5,R.f/"eff.log"),"wait 1"); P0["effS"]=near("BuildingHealth",x,z,3)[0][1]
    for a in("skull","cabin"): x,z,r=stand(a); q=near("BuildingHealth",x,z,4) ; P0[a]=q[0][1] if q else (x,G.pos()[1],z)
    # start beside the first fire, on the ground
    x,z,r=stand("fire"); s0=G.pos(); T.start=(s0[0],s0[1],s0[2]); T.end=(s0[0],s0[1]+90,s0[2])
    e2e.segments(t,"[segment]\nid       = %s\nname     = e2e every blueprint\ncategory = e2e\nspawn    = %.2f %.2f %.2f 0.00 0.00\nstart    = zone %.2f %.2f %.2f 3.00\nend      = zone %.2f %.2f %.2f 3.00\nsplit    = Finish"%((ab.SPOT,x,s0[1]+1,z-13)+T.start+T.end))
    R.do("wait 3","capture t54pre","waitidle 30","wait 1")
    import pickle; pickle.dump((str(S.f),ab.SPOT,T.plots,T.width,T.gate,T.start,T.end,T.centre,P0,None,R.at,None,ev),open("h28.pkl","wb")); print("set up",S.f)
def go():
    S,T,R,P0,W,ev=attach_(); x,z=T.plots["fire"]
    def stand(a): x,z=T.plots[a]; w=T.width[a]; R.do(probe("Stand",x,z-w/2-3,0),"wait .7"); return x,z,max(8,w/2+4)
    ab.SPOT+="b"; s0=T.start
    e2e.segments(t,"[segment]\nid       = %s\nname     = e2e every blueprint\ncategory = e2e\nspawn    = %.2f %.2f %.2f 0.00 0.00\nstart    = zone %.2f %.2f %.2f 3.00\nend      = zone %.2f %.2f %.2f 3.00\nsplit    = Finish"%((ab.SPOT,x,s0[1]+1,z-13)+T.start+T.end))
    R.do("tab close","select "+ab.SPOT,"go "+ab.SPOT,"wait 2",SPENT,"tp %.2f %.2f %.2f 0"%T.start,"wait .3",probe("Stand",T.start[0]+3.6,T.start[2],0),"wait .4"); st=G.get(P,S.M+"._timer.Status"); assert st=="running",st
    W={a:(T.plots[a][0],T.plots[a][1],max(8,T.width[a]/2+4)) for a in WANT}; first=[]
    x,z,r=W["fire"]; r_=R.do(T.clock(),probe("Drawn",x,z,r,R.f/"first.run.txt"),"shot run_first"); 
    for a in WANT:
        stand(a); x,z,r=W[a]; R.look(a+"_before",x,z,r)
        s=dens(R,a,x,z,r,(nearest("BuildingHealth",P0[a],max(4,T.width[a]/2+2)) or nearest("BuildingHealthChunk",P0[a],T.width[a]/2+3))); ev.append((a,P0[a],x,z,r,s)); print("  broke",a,"at %.2f"%s[0][0],flush=True)
    R.do("wait 2"); R.finish(); shots(R.f,["run_first"])
    import pickle; pickle.dump((str(S.f),ab.SPOT,T.plots,T.width,T.gate,T.start,T.end,T.centre,P0,W,R.at,R.c,ev),open("h28.pkl","wb")); print(S.f)
def attach_():
    import pickle; d=pickle.load(open("h28.pkl","rb")); ab.SPOT=d[1]
    class Q: pass
    S=Q(); S.f=Path(d[0]); S.T=T=ab.Test(t,S.f,A); S.M=T.run_module; T.plots,T.width,T.gate,T.start,T.end,T.centre=d[2:8]; R=Rec(S,None); R.at=d[10]; R.c=d[11]; return S,T,R,d[8],d[9],d[12]
def look_():
    S,T,R,P0,W,ev=attach_()
    def rep(tag,only):
        x,z,r=W["fire"]; q=play(R,0,x,z,r,6,.05,tag+"first",True); print("== start, flames smoke light at the fire:",[("%.2f"%c,fl(at_(l,P0["fire"]))) for c,l in q],"run",fl(at_(ab.things((R.f/"first.run.txt").read_text(encoding="utf-8")),P0["fire"]))); sheet(R,tag+"first",6,3)
        for a,p,x,z,r,s in [e for e in ev if not only or e[0] in only]:
            w=T.width[a]/2+1 if a=="cabin" else 1.3; t0=s[0][0]-.05; q=play(R,t0-.5,x,z,r,40,.0,tag+a,False)+play(R,t0+2.2,x,z,r,5,.5,tag+"L"+a,False)
            print("==",tag,a,"t %.2f"%t0); print("   run   ",line(s,p,t0,w)); print("   replay",line(q,p,t0,w))
            d=[(round(c-t0,2),)+twice(l) for c,l in q if twice(l)[0]]; print("   twice:",d[:1],"..",d[-1:],len(d),"| meshes run",[mesh(l,p,w) for c,l in s][::6],"replay",[("%+.2f"%(c-t0),mesh(l,p,w)) for c,l in q][::5])
        sheet_=[]
        for a in FIRES+("skull","cabin","effS"):
            q={e[0]:e for e in R.at}[a+"_before"]; R.do("set %s %s.Paused true"%(P,R.c),"set %s %s._camSnap true"%(P,S.M),"set %s %s.T %.4f"%(P,R.c,q[4][0]+.004),"wait .8","shot %s_%s"%(tag,a+"_before"),"wait .2")
        shots(R.f,["%s_%s_before"%(tag,a) for a in WANT]); R.sheet(tag,480)
        print("LOG"); logs()
    MODE_=sys.argv[1]; sub=sys.argv[2:]; x,z,r=W["fire"]
    def ownlist(n):
        for a in WANT: x_,z_,r_=W[a]; R.do(probe("Drawn",x_,z_,r_,R.f/("own%s_%s.txt"%(n,a))))
        print("  own fires lit",n,[G.get(near("Fire2",P0[a][0],P0[a][2],3)[0][0],"Fire2.Lit") for a in FIRES])
    if MODE_ in("gone","own"): rep(MODE_,sub)
    if MODE_=="own0":
        T.stop(); R.do("restore t54pre","waitidle 40","wait 3",probe("Stand",x,z-6,0),"wait 1.5"); ownlist("0"); R.do("shot own0","wait .2","tab close","select "+ab.SPOT,"go "+ab.SPOT,"wait 2","call %s %s.ToggleReplayCamera"%(P,S.M),"wait 2","set %s %s._camView FirstPerson"%(P,S.M)); print("camera",G.get(P,S.M+"._camOn"),"length",G.get(P,R.c+".Duration")); shots(R.f,["own0"])
    if MODE_=="own1":
        T.stop(); R.do("wait 2",probe("Stand",x,z-6,0),"wait 1.5"); ownlist("1"); R.do("shot own1","wait .2"); shots(R.f,["own1"])
        for a in WANT:
            A_,B_=[ab.things((R.f/("own%s_%s.txt"%(n,a))).read_text(encoding="utf-8")) for n in "01"]; print("  own",a,"before/after",len(A_),len(B_),ab.line_of(ab.differences(A_,B_))[:240] or "same")
        logs()

if __name__=="__main__": {"run":run,"go":go}.get(sys.argv[1],look_)()
