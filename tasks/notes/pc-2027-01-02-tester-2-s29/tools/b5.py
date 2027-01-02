# the third film, from nearer, grass off, the game slowed once one comes down: a landing, asked many times a second: the birds within 26 m, and a picture after each look at one that comes down
LA={"log":[],"try":[]}
def land2(r_,out):
    ME=me(); end=time.time()+50; H=[]; due=0; up_={}; k=0
    F_=("lb_Bird.flying","lb_Bird.landing","lb_Bird.perched","lb_Bird.onGround","Transform.position")
    def ask(hs):
        q=g.run(S.elapsed(r),*["get %s %s"%(h,f) for h in hs for f in F_],errors_ok=True); o={}
        for i,h in enumerate(hs):
            z=q[1+5*i:6+5*i]
            if any(v.error for v in z): continue
            m=S.PLACE.search("\n".join(z[4].lines)); o[h]=[" ".join(v.lines).split("=",1)[-1].strip()[:4]=="True" for v in z[:4]]+[tuple(float(v) for v in m.groups())]
        return S.number(q[0]),o
    while time.time()<end and len(LA["try"])<4:
        if time.time()>due: H=[h for h,a in S.nearest(r,"lb_Bird",32) if math.hypot(a[0]-ME[0],a[2]-ME[2])<20][:6]; due=time.time()+3
        if not H: g.run("wait 0.2"); continue
        t,o=ask(H)
        for h,v in o.items():
            p0=up_.get(h); up_[h]=(t,v[4][1],(p0[2] if p0 and v[0] else t)) 
            if v[0] and p0 and p0[1]-v[4][1]>0.15 and t-up_[h][2]>0.5 and v[4][1]<ME[1]+5:
                g.run("set %s 0.1"%TS); T={"h":h,"pics":[("seen",t,t,v)]}
                for _ in range(14):
                    look(ME,v[4],None,0.0); n="l%d"%k; k+=1; S.moment(r,out,n); t,o2=ask([h]); 
                    if h not in o2: break
                    v=o2[h]; T["pics"].append((n,round(out["at"][n]["t"],2),round(t,2),v))
                    if v[3]: break
                g.run("set %s 1"%TS)
                if v[3]: g.run("wait 0.9"); look(ME,v[4],None,0.0); n="l%d"%k; k+=1; S.moment(r,out,n); t,o2=ask([h]); T["pics"].append((n,round(out["at"][n]["t"],2),round(t,2),o2.get(h))); T["down"]=True; T["name"]=val(h,"GameObject.name")
                LA["try"].append(T); up_={}; break
        if LA["try"] and LA["try"][-1].get("down"): g.run("wait 2"); return
def go(r_,out): g.run("tp 651 96 -673 90","set %s 0"%TE,"wait 2")
SB="e2e-s29-birdb%s"%time.strftime("%M%S"); OO=S.film(r,SB,[(1.5,go,None),(0,land2,None),(0,("wait 0.5",),"end")],state={"hands":True})
for T in LA["try"]: show(T["h"],T.get("name"),T.get("down")); [show("   ",q) for q in T["pics"]]
import json; json.dump([LA["try"],SB],open("C:/ForestCopies/s29-land.json","w")); show(SB,{k:round(v["t"],2) for k,v in OO["at"].items()})
