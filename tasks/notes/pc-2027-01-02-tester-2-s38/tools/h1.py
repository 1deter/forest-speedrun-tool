# T-2152: a house boat (a cabin on a raft) that floats: hit until it leans, a part off, the game's own Repair(), 26 looks
r.step="s38h1"; b.clean(r); SID="e2e-s38-boat"; H={}; N_="boat"
def bh():
    f=[q for q in S.nearest(r,"BuildingHealth",45)]; return f[0] if f else (None,None)
def launch(r,out):
    g.run("tp %.0f %.0f %.0f 0"%SEA,"wait 1.2",P_("Make","HouseBoat"),"wait 0.5",errors_ok=True); a=g.run(P_("Place"),"wait 0.3",P_("Build",SEA[0],SEA[2],24),"wait 2.5",errors_ok=True,timeout=60); show([b.said(q)[:120] for q in a if q.lines][:3])
    h,p=bh(); show("boat",h,p,"all",S.nearest(r,"BuildingHealth",45)[:4],"rafts",rafts()[:3]); H["at"]=(p[0],p[2]); H["h"]=h; H["y0"]=p[1]
    g.run("wait 2"); show("bobs / floats: height now",bh()[1])
def act(r,out):
    M.mend(H["at"],N_)(r,out); show("did",out.get("did"),"now",bh())
def after(r,out): g.run("wait 1"); show("health",g.run("get %s BuildingHealth.Hp"%H["h"],errors_ok=True)[0].lines)
out=S.film(r,SID,[(1.5,launch,None),(0,act,None),(0,after,None),(0,("wait .5",),"end")],state={"hands":True})
NN=(N_+"-whole",N_+"-hurt",N_+"-repaired"); show("changed",b.changed(r,NN[0],NN[1]),b.changed(r,NN[1],NN[2]),"whole against repaired",b.changed(r,NN[0],NN[2]),{k:len(b.of_run(r,k) or []) for k in NN})
mk=S.show(r,SID); own=lambda t: t.sort not in("skinned","particles") and not re.search("BillBoard",t.mesh+t.mats)
b.same(r,out,NN,"a floating cabin: whole, hurt, repaired",only=own)
if N_+"-repair" in out.get("through",{}): show("looks in the run",[len(q) if hasattr(q,"__len__") else q for q in out["through"][N_+"-repair"]["many"]]); b.never_missing(r,out,N_+"-repair","the floating cabin repaired")
S.beside(r,out,NN,"whole, a part off, whole",crop=None); S.over(r,mk); show(errs(mk)[:4])
im=Image.new("RGB",(1440,540))
for i,n in enumerate(NN):
    for j,t in enumerate(("run","replay")): im.paste(Image.open(r.folder/("%s-%s.png"%(t,n))).convert("RGB").resize((480,270)),(i*480,j*270))
im.save("C:/ForestCopies/s38-h1.jpg",quality=85)
