# the same, his skin read in the very frames after noclip ends; flat distance; are they swinging at him? Then a WATCH with them round him
DQ=['call %sbloodPropertyBlock.GetFloat "_Damage%d"'%(ST_,i) for i in (1,2,3,4)]+["get %sHealth"%ST_,"get static:BleedBehavior BloodAmount"]
cl=lambda q:[(z.error or " ".join(z.lines)).replace("  (Single)","").split("returned ")[-1].split("= ")[-1][:12] for z in q]
def nearf():
    h=me(); return sorted((round(math.hypot(h[0]-p_[0],h[2]-p_[2]),1),k) for k,p_ in F35.bodies(r))
def come(ks=(1.5,2)):
    r.cheats(GodMode=False,NoEnemies=False); g.run("wait 2"); [F35.call(r,"male",k) for k in ks]
def gone(): r.cheats(GodMode=True,NoEnemies=True); g.run("wait 3")
gone(); b.clean(r); wash(); show("washed",cl(g.run(*DQ,errors_ok=True)),nearf())
g.run("tab close","call "+V18.path(r,"ToggleNoclip"),"wait 1"); show("noclip",V18.get(r,"NoclipOn")); come(); N2=[]; bad=[]; sw={}
end=time.time()+22
while time.time()<end:
    F35.angry(r); q=nearf(); N2.append([v[0] for v in q[:2]])
    for v,k in q[:2]:
        t_=vl("get %s Animator.GetCurrentAnimatorStateInfo(0).tagHash"%k)[0] if 0 else ""
    c_=cl(g.run(*DQ,errors_ok=True)); (c_[:4]!=["0"]*4 or c_[5]!="0") and bad.append(c_)
n_=nearf(); h_=me(); p_=dict((k,p) for k,p in F35.bodies(r)).get(n_[0][1]) if n_ else None
if p_: g.run("wait 0.1"); r.shot("e6-in")
q=g.run("call %s %s.EndNoclip \"the step\""%(e2e.PLUGIN,g.mod(V18.VIEWS)),*DQ,errors_ok=True); show("in noclip, flat metres of the nearest two",N2); show("readings not clean",len(bad),bad[:2]); show("the frames right after",V18.get(r,"NoclipOn"),cl(q[1:]))
g.run("wait 1.5"); show("1.5 s later, damage on",cl(g.run(*DQ,errors_ok=True))); r.shot("e6-out")
gone(); wash(); show("washed",cl(g.run(*DQ,errors_ok=True)),nearf()[:2]); g.run("set static:BleedBehavior BloodAmount 0")
# a WATCH with two beside him
come(); t0=time.time()
while time.time()-t0<8 and not (nearf() and nearf()[0][0]<6): g.run("wait 0.2")
wash(); g.run("set static:BleedBehavior BloodAmount 0"); r.cheats(NoEnemies=False,GodMode=False); show("before WATCH",cl(g.run(*DQ,errors_ok=True)),nearf()[:2])
mk=S.show(r,SH); S.view(r,"FirstPerson"); show("in it",cl(g.run(*DQ,errors_ok=True)),nearf()[:2]); g.run("call %s._clock.TogglePause"%S.runner(r)); W_r=[]
for _ in range(12): g.run("wait 0.6"); W_r.append(cl(g.run(*DQ,errors_ok=True)))
show("playing",sorted({str(v) for v in W_r})); r.cheats(NoEnemies=True,GodMode=False); x.leave(r); q=g.run(*DQ,errors_ok=True); show("after ESC",cl(q),nearf()[:2],errs(mk)); r.shot("e6-esc"); gone()
sheet("e6",(["e6-in"] if p_ else [])+["e6-out","e6-esc"],3,".png"); i=Image.open(r.folder/"e6.jpg"); i.thumbnail((1600,800)); i.save("C:/ForestCopies/s30-e6.jpg",quality=82)
