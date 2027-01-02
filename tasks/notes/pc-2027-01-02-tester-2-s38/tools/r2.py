# no run: does any axe stroke reach the raft he stands on, and what of BuildingHealth can be called
def pos(): q=[z for z in rafts() if e2e.dist(z[1],SEA)<120]; return q[0] if q else (None,None)
raft(); h,p=pos(); f=b.of(r,"BuildingHealth",p[0],p[2],8); hh=f[0][0]; hp=lambda: S.number(g.run("get %s BuildingHealth.Hp"%hh,errors_ok=True)[0])
show([l[:110] for l in g.run("members BuildingHealth Hit",errors_ok=True)[0].lines][:14],[l[:110] for l in g.run("members BuildingHealth Damage",errors_ok=True)[0].lines][:8])
q=[float(v) for v in S.PLACE.search("\n".join(g.run("get %s RaftPush._driverPos.position"%h)[0].lines)).groups()]; show("raft",p,"seat",q,"hp",hp())
g.run("call static:TheForest.Utils.LocalPlayer Inventory.Equip 80 false","wait 1",errors_ok=True); b.drawn(r,"run-t0",p[0],p[2],7)
for dx,dz,yaw,t_ in ((0,0,0,70),(0,0,180,40),(0,0,90,55),(0,0,270,55),(0,1,0,85)):
    g.run("tp %.2f %.2f %.2f %d"%(q[0]+dx,q[1]+1.6,q[2]+dz,yaw),"wait 1",*S.tilt(t_),"wait .3","press Fire1","wait 1.3",errors_ok=True); show((dx,dz,yaw,t_),me(),hp())
r.shot("r2"); im=Image.open(r.folder/"r2.png").convert("RGB").resize((800,450)); im.save("C:/ForestCopies/s38-r2.jpg")
