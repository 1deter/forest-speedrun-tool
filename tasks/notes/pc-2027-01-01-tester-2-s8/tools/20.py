t0=time.time(); BB.clean(r); SID="e2e-s8-istart4"; x=r.shared("replays")
g.run("tp 448 76 109 0","wait 3"); st=S.nearest(r,"PickUp",40,"stick")[0][1]; show("stick",st)
def near(): return [q for q in S.nearest(r,"PickUp",5,"stick") if e2e.dist(q[1],st)<1.6]
def ready(r):
    b(*['call static:TheForest.Utils.LocalPlayer Inventory.RemoveItem 57 8 false false']); return [*S.before_it(st,1,60),"wait 1.5"]
def armed(r,o):
    global st
    for h,p in S.nearest(r,"PickUp",40,"stick")[:4]:
        st=p
        for back,pitch in ((1,60),(0.7,70),(1.4,45)):
            a=S.many(r,57); g.run(*S.before_it(p,back,pitch),"wait 1"); r.shot("is-wait"); n0=len(near()); r.real("key",0,"12",1.2); g.run("wait 0.3")
            if S.many(r,57)!=a: break
        else: continue
        break
    show("stick",st,"bag",a,S.many(r,57),"there",n0,len(near()),"clock",g.run(S.elapsed(r))[0].lines); S.moment(r,o,"taken")
F_=x.first(r); H_=F_.holding; c_=[0]
def hold_(g_):
    c_[0]+=1; return True if sid_[0] and c_[0]>=1 and not done_[0] else H_(g_)
sid_=[False]; done_=[False]; ou_=r.until
def until_(what,fn,sec=60):
    if what.startswith("the wait for the first move at e2e-s8"): g.run("wait 3"); return True
    return ou_(what,fn,sec)
r.until=until_
try: out=S.film(r,SID,[(2,("wait 0.2",),"later")],state={"hands":True,"prepare":ready,"start":"item 57 change"},at=(st[0]+1,st[1],st[2]),armed=armed)
finally: r.until=ou_
show([l for l in out["said"] if "world" in l],{k:round(v["t"],2) for k,v in out["at"].items()},"s",round(time.time()-t0))
g.run("tp %.1f %.1f %.1f 270"%(st[0]+6,st[1]+1,st[2]),"wait 2"); show("own stick before WATCH",len(near()))
mk=S.show(r,SID); S.view(r,"FirstPerson"); show(re.findall(r"Replay world: the run changed[^\r\n]*",r.said(mk)))
for n,t in (("t0",0.0),("t02",0.2),("taken",out["at"]["taken"]["t"])): g.run(*S.stand(r,t)); r.shot("is-"+n)
x.leave(r); g.run("wait 1"); show("own stick after",len(near()),errs(mk)[:3],"s",round(time.time()-t0))
