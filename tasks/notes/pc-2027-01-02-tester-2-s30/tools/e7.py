# noclip once more until one has stood at him for 8 s, then ended; the skin in the frames right after. Then the WATCH, God mode on until it has begun
gone(); b.clean(r); wash(); g.run("tab close","call "+V18.path(r,"ToggleNoclip"),"wait 1"); show("noclip",V18.get(r,"NoclipOn")); come((1.5,2,2.5)); N2=[]; bad=[]; close=0; end=time.time()+40; lt=time.time()
while time.time()<end and close<8:
    F35.angry(r); q=nearf(); N2.append(q[0][0] if q else 99); now=time.time(); close=close+now-lt if N2[-1]<3 else 0; lt=now
    c_=cl(g.run(*DQ,errors_ok=True)); (c_[:4]!=["0"]*4 or c_[5]!="0") and bad.append(c_)
n_=nearf(); p_=dict((k,p) for k,p in F35.bodies(r)).get(n_[0][1]) if n_ else None; r.shot("e7-in")
q=g.run("call %s %s.EndNoclip \"the step\""%(e2e.PLUGIN,g.mod(V18.VIEWS)),*DQ,errors_ok=True); show("flat metres",N2,"stood near for",round(close,1)); show("not clean",len(bad),bad[:2],"right after the end",V18.get(r,"NoclipOn"),cl(q[1:]))
L_=[]
for _ in range(8): g.run("wait 0.4"); L_.append(cl(g.run(*DQ,errors_ok=True))); 
show("damage on, 3 s",L_[0],L_[-1]); gone(); b.clean(r); wash()
r.cheats(GodMode=True,NoEnemies=False); g.run("wait 1"); [F35.call(r,"male",k) for k in (1.5,2)]; g.run("wait 3"); wash_=lambda: g.run("call %sGotCleanReal"%ST_,"set static:BleedBehavior BloodAmount 0","set %sHealth 100"%ST_,errors_ok=True); wash_(); show("before WATCH",cl(g.run(*DQ,errors_ok=True)),nearf()[:3])
mk=S.show(r,SH); S.view(r,"FirstPerson"); r.cheats(GodMode=False); show("own ones hidden",len(F35.bodies(r,hidden=True))); a_=cl(g.run(*DQ,errors_ok=True)); g.run("call %s._clock.TogglePause"%S.runner(r)); W_r=[]
for _ in range(12): g.run("wait 0.6"); W_r.append(cl(g.run(*DQ,errors_ok=True)))
show("in it",a_,"playing",sorted({str(v) for v in W_r})); x.leave(r); q=g.run(*DQ,errors_ok=True); show("after ESC",cl(q),nearf()[:3],errs(mk)); r.shot("e7-esc"); gone()
sheet("e7",["e7-in","e7-esc"],2,".png"); i=Image.open(r.folder/"e7.jpg"); i.thumbnail((1400,800)); i.save("C:/ForestCopies/s30-e7.jpg",quality=82)
