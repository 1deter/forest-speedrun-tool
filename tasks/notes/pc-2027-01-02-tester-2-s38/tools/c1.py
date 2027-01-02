# T-1213: a live rabbit held, put into a cage by the game's key and taken out again, in a run
r.step="s38c1"; b.clean(r); SID="e2e-s38-cage"; K_={}
def ready(r): K_["at"]=up("Cage",636,-711); show("cage",b.of(r,"RabbitCage",*K_["at"],8)); return M.to_start(r)
def cg(): f=b.of(r,"RabbitCage",*K_["at"],8); return f[0]
def n_(): return [(z.error or " ".join(z.lines)).split("=",1)[-1].strip()[:16] for z in g.run("get %s RabbitCage.Rabbits"%cg()[0],"get %s Inventory.RightHand._itemId"%LP,errors_ok=True)]
def see(n): return lambda r,out:(g.run(*b.look_at(*K_["at"],back=3),*S.tilt(25),"wait .5"),b.seen(n,*K_["at"],5)(r,out))
def put(r,out):
    h,p=cg(); i=int(S.number(g.run("get %s RabbitCage._rabbitAliveItemId"%h)[0])); g.run(S.add(i,1),"wait .3","call static:TheForest.Utils.LocalPlayer Inventory.Equip %d false"%i,"wait 1.5",errors_ok=True); show("item",i,"cage, hand",n_())
    out["near"]=[]
    for d in (1.6,1.2,2.2):
        g.run(P_("Stand",p[0],p[2]-d,0),*S.tilt(30),"wait .8","press Craft","wait 1.5",errors_ok=True); out["near"].append((d,n_()))
        if n_()[0][0]!="0": break
    show("after Craft",out["near"])
def take(r,out):
    h,p=cg()
    for d in (1.6,1.2,2.2):
        g.run(P_("Stand",p[0],p[2]-d,0),*S.tilt(30),"wait .8","press Take","wait 1.5",errors_ok=True); show("after Take",d,n_())
        if n_()[0][0]=="0": break
out=S.film(r,SID,[(1.5,see("empty0"),None),(0,put,None),(0,see("rabbit-in"),None),(0,take,None),(0,see("rabbit-out"),None),(0,("wait .5",),"end")],state={"hands":True,"prepare":ready})
NN=("empty0","rabbit-in","rabbit-out"); print("changed"); show("changed",b.changed(r,NN[0],NN[1]),b.changed(r,NN[1],NN[2]))
mk=S.show(r,SID); b.same(r,out,NN,"a cage: empty, a rabbit in, out",skinned=.2); S.beside(r,out,NN,"in and out at its moment",crop=None); S.over(r,mk); show(errs(mk)[:4])
im=Image.new("RGB",(1440,540))
for i,n in enumerate(NN):
    for j,t in enumerate(("run","replay")): im.paste(Image.open(r.folder/("%s-%s.png"%(t,n))).convert("RGB").resize((480,270)),(i*480,j*270))
im.save("C:/ForestCopies/s38-c1.jpg",quality=85)
