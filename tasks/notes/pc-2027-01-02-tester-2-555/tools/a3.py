# step 2 (and 4): what the tweened copies show, three reads and three pictures over 2 s
RC=S.runner(r); DI=(1560,800,1900,1070); KS=range(16)
BN=[S.value(q)+"."+str(i) for i,q in enumerate(g.run(*["get %s._blinks[%d].name"%(DS,k) for k in KS],errors_ok=True))]
def vals():
    q=g.run(*["get %s._blinks[%d].value"%(DS,k) for k in KS],errors_ok=True); return tuple(y.error or S.value(y) for y in q)
def still(n,sec=2.0):
    v=[];ims=[]
    for i in range(3):
        v.append(vals()); r.shot("%s-%d"%(n,i)); ims.append(Image.open(r.folder/("%s-%d.png"%(n,i))).convert("RGB").crop(DI)); g.run("wait %.2f"%(sec/2)) if i<2 else None
    df=[max(e_[1] for e_ in ImageChops.difference(ims[0],c).getextrema()) for c in ims[1:]]
    show(n,"T",x.get(r,"_clock.T"),"paused",x.get(r,"_clock.Paused"),"stands",S.value(g.run("get %s._stands"%DS)[0]),"reads same",len(set(v))==1,"picture: largest difference",df)
    show("   ",[(a[:14],c) for a,c in zip(BN,v[0])]); ims[0].save(r.folder/(n+"-c.png")); return v
low=o["at"]["low2"]["t"]; l3=o["at"]["low3"]["t"]; well=o["at"]["well"]["t"]
g.run(*S.stand(r,low)); still("s-pause")
g.run(*S.stand(r,well)); still("s-well",0.6)
g.run(*S.stand(r,l3)); still("s-jump")
g.run(*S.stand(r,19.0)); g.run("call %s._clock.TogglePause"%RC,"wait 3"); still("s-end")
show("end over?",b("get %s._clock.AtEnd"%RC,"get static:UnityEngine.Time timeScale"))
