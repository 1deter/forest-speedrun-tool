# T-2251: real cannibals at him in noclip, the skin read before, during and after; then in a replay. Clean before, no cannibal before noclip is on
F35=P.load_file(e2e.ROOT/"tests"/"rounds"/"35_fights.py","r35h"); V18=r.shared("18_views"); ST_=LP+" Stats."
def D():
    q=g.run(*['call %sbloodPropertyBlock.GetFloat "_Damage%d"'%(ST_,i) for i in (1,2,3,4)],"get %sIsBloody"%ST_,"get %sHealth"%ST_,"get static:BleedBehavior BloodAmount",errors_ok=True)
    return [(z.error or " ".join(z.lines)).replace("  (Single)","").split("returned ")[-1].split("= ")[-1][:30] for z in q]
def near_():
    h=me(); return round(min([99]+[math.dist(h,p_) for _,p_ in F35.bodies(r)]),1)
def wash(): r.cheats(GodMode=True,NoEnemies=True); g.run("wait 1","call %sGotCleanReal"%ST_,"set %sHealth 100"%ST_,"set %sHealthTarget 100"%ST_,"wait 0.5",errors_ok=True)
b.clean(r); show("clean",me(),vl("get %s IsInCaves"%LP,"get %sHealth"%ST_)); wash(); show("washed",D(),near_())
g.run("tab close","call "+V18.path(r,"ToggleNoclip"),"wait 1"); show("noclip",V18.get(r,"NoclipOn"),me()); r.cheats(GodMode=False,NoEnemies=False); g.run("wait 2")
if V18.get(r,"NoclipOn")!="True": raise SystemExit("noclip did not start")
for k in (1.5,2,2.5): F35.call(r,"male",k)
tr_=[]; end=time.time()+32; best=99
while time.time()<end:
    F35.angry(r); g.run("wait 0.5"); n_=near_(); tr_.append((n_,D()))
    if n_<best: best=n_; (n_<4 and r.shot("e3-near"))
show("noclip, nearest each second",[t[0] for t in tr_]); show("all readings of the skin",sorted({str(t[1]) for t in tr_})); show("log",[l[21:160] for l in r.said(0).splitlines()[-400:] if "hit" in l.lower() and "player" in l.lower()][-3:] if 0 else "")
r.cheats(NoEnemies=True); g.run("wait 1"); g.run("call %s %s.EndNoclip \"the step\""%(e2e.PLUGIN,g.mod(V18.VIEWS)),"wait 1"); r.cheats(GodMode=True); show("after noclip",D(),V18.get(r,"NoclipOn")); r.shot("e3-after")
sheet("e3",(["e3-near"] if best<4 else [])+["e3-after"],2,".png"); i=Image.open(r.folder/"e3.jpg"); i.thumbnail((1400,800)); i.save("C:/ForestCopies/s30-e3.jpg",quality=82)
