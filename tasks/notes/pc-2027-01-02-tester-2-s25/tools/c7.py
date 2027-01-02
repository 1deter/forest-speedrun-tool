# from which side the chair is taken (plain, no load), then the same side after RESTART while sitting
b.clean(r); e=b.put(r,"Chair",636,-709,back=6); show(e or "built"); SIDES={"S":(0,-1,0),"N":(0,1,180),"W":(-1,0,90),"E":(1,0,270)}; good=None
def come(s,d=2.2):
    at=B_()[1]; dx,dz,yaw=SIDES[s]; g.run("tp %.2f %.2f %.2f %d"%(at[0]+dx*6,at[1]+.5,at[2]+dz*6,yaw),"wait 0.6","tp %.2f %.2f %.2f %d"%(at[0]+dx*d,at[1]+.5,at[2]+dz*d,yaw),*S.tilt(25),"wait 1.2")
for s in SIDES:
    come(s); q=g.run("call %s activateBench.checkForCloseWall"%B_()[0],errors_ok=True)[0]; E_(); v=S.value(st_(s+" wall "+" ".join(q.lines)[-12:])[2])
    if v.startswith("True"): good=good or s; r.shot("sit"+s); E_(); st_(s+" up"); g.run("wait 0.5")
show("good",good)
if good:
    for d in (1,2): come(good); E_(); st_("plain sit %d"%d); E_(); st_("plain up %d"%d)
    clock.make_state(r,"e2e-s25-chair3",(650.0,LAND[1],-700.0),hands=True,start="manual"); come(good); E_(); st_("sits"); g.run("restart e2e-s25-chair3","wait 1",timeout=300); st_("RESTART"); come(good); st_("came")
    for n in range(4): E_(); st_("E no. %d"%(n+1))
    fr_("end")
