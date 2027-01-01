# the noose: does its rope sway by itself, standing set and sprung; and is the replay at rest?
r.step="5b-6"; W0=(636.18,-709.19)
def ropes(f): return [(t.mesh,)+tuple(round(v,1) for v in t.p) for t in BB.ALL.things((r.folder/(f+".txt")).read_text(encoding="utf-8")) if t.mesh in ("rope","noose_tight2") and "Trap_Rope" in t.root+"Trap_Rope"]
mk=S.show(r,"e2e-5b-traps"); O_=BB.side(r).known(r,"e2e-5b-traps")
for n in ("noose-set","noose-sprung"):
    for d in (-1,-0.5,0,0.5,1): g.run(*S.stand(r,O_["lists"][n]["t"]+d)); BB.drawn(r,"rp",*W0,7); show("replay",n,d,ropes("rp"))
S.over(r,mk); g.run("select e2e-5b-traps","restart e2e-5b-traps","wait 3",*BB.look_at(*W0,back=7),timeout=120)
def six(tag):
    for i in range(6): BB.drawn(r,"lv",*W0,7); show("live",tag,i,ropes("lv")); g.run("wait 0.5")
six("set"); show(BB.call(r,"trapTrigger",*W0,"SprungTrap",within=9)); g.run("wait 2"); six("sprung"); g.run("wait 15"); six("15 s later")
