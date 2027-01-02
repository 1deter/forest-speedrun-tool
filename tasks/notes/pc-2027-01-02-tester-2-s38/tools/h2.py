# T-2152 again, seen from the surface and mended by the game's own Repair(): a stronger look for a part that comes off
r.step="s38h2"; b.clean(r); SID="e2e-s38-boat2"; H={}
hpv=lambda: S.number(g.run("get %s BuildingHealth.Hp"%H["h"],errors_ok=True)[0])
def eye(r): p=H["at"]; g.run("tp %.2f 42.60 %.2f 0"%(p[0]-3,p[1]-9),"wait .2",*S.tilt(0),"wait .15")
def see(n):
    def act(r,out): eye(r); b.seen(n,*H["at"],9)(r,out)
    return act
def launch(r,out):
    g.run("tp %.0f %.0f %.0f 0"%SEA,"wait 1.2",P_("Make","HouseBoat"),"wait 0.5",P_("Place"),"wait 0.3",P_("Build",SEA[0],SEA[2],24),"wait 4",errors_ok=True,timeout=60)
    f=S.nearest(r,"BuildingHealth",45)[0]; H["h"]=f[0]; H["at"]=(f[1][0],f[1][2]); show("boat",f,"health",hpv(),"chunks",S.nearest(r,"BuildingHealthChunk",45)[:3],"floats as a raft:",[z for z in rafts() if e2e.dist(z[1],f[1])<2])
def hurt(r,out):
    w=hpv()
    for n in range(20):
        g.run(P_("Use",*H["at"],7,r.folder/"boat-use.log"),"wait .4",errors_ok=True); b.drawn(r,"run-boat-now",*H["at"],9)
        if b.changed(r,"boat-whole","boat-now")>=8: break
    show("hits",n+1,"health",w,"->",hpv(),"a part off",b.smash(r,*H["at"],kind="BuildingHealthChunk",within=9)); g.run("wait 2")
def fix(r,out): q=b.through(r,out,"boat-repair",H["at"],9,["call %s BuildingHealth.Repair"%H["h"]],24,0.08); g.run("wait 1.5"); show("Repair()",[z_.error for z_ in q],"health",hpv())
out=S.film(r,SID,[(1.5,launch,None),(0,see("boat-whole"),None),(0,hurt,None),(0,see("boat-hurt"),None),(0,fix,None),(0,see("boat-mended"),None),(0,("wait .5",),"end")],state={"hands":True})
NN=("boat-whole","boat-hurt","boat-mended"); show("changed",b.changed(r,NN[0],NN[1]),b.changed(r,NN[1],NN[2]),"whole against mended",b.changed(r,NN[0],NN[2]))
mk=S.show(r,SID); own=lambda t: t.sort not in("skinned","particles") and not re.search("BillBoard|CausticsLight",t.mesh+t.mats+t.root)
b.same(r,out,NN,"a floating cabin: whole, hurt, mended",only=own); show("looks in the run",[len(q) for q in out["through"]["boat-repair"]["many"]]); b.never_missing(r,out,"boat-repair","the floating cabin repaired")
S.beside(r,out,NN,"whole, crooked, whole",crop=None); S.over(r,mk); show(errs(mk)[:4])
im=Image.new("RGB",(1440,540))
for i,n in enumerate(NN):
    for j,t in enumerate(("run","replay")): im.paste(Image.open(r.folder/("%s-%s.png"%(t,n))).convert("RGB").resize((480,270)),(i*480,j*270))
im.save("C:/ForestCopies/s38-h2.jpg",quality=85)
