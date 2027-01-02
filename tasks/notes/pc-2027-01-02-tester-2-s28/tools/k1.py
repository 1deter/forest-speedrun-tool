# T-2890 step 1: the crane. Built as in sitting 26 (b1, b3, b4), then RESTART, Quick load, Go and a RESTART to the state without it, nothing ended first
exec(open(str(e2e.ROOT/"tasks/notes/pc-2027-01-02-tester-2-s25/tools/c0.py"),encoding="utf-8").read(),globals())
T_=lambda: g.run("press Take","wait 2")
RID=r"let go of|left the|up from|still |right before|NOT RESTORED|not restored|could not be|Exception|\[Error"
def tells(mk): return [l[l.find("] ")+2:][:60]+" .. "+" ; ".join(re.findall(r"[^;,.(]*(?:%s)[^;,.)]*"%RID,l))[:200] for l in r.said(mk).splitlines() if "Bridge" not in l and re.search(RID,l)][:8]
b.clean(r); CLEAN=b.CLEAN; e=b.put(r,"Crane",640,-712,back=8); show(e or "built"); gh=[q for q in ghosts() if "Crane" in q[1]]; show(gh)
if gh: g.run(b.ALL.probe("Build",gh[0][2],gh[0][3],6),"wait 3",errors_ok=True,timeout=60)
c=S.nearest(r,"CraneTrigger",60)[0][0]
g.run("call %s CraneTrigger._platformTr.Translate 0 %.2f 0"%(c,97.9-44.54),"wait 1",errors_ok=True)
def tc(): return [float(v) for v in S.PLACE.search("\n".join(g.run("get %s CraneTrigger.transform.position"%c)[0].lines)).groups()]
def cs(t):
    q=g.run("get %s CraneTrigger._state"%c,"get static:Grabber Filter","get %s CraneTrigger._platformTr.position.y"%c,errors_ok=True); show(t,me(),"crane",[(v.error or " ".join(v.lines).split("=",1)[-1]).strip()[:22] for v in q]); fr_("   he")
def atc():
    p_=tc(); g.run("tp %.2f %.2f %.2f 0"%(p_[0]+.3,p_[1]+1.3,p_[2]-6),"wait 0.6","tp %.2f %.2f %.2f 0"%(p_[0],p_[1]+1.4,p_[2]-1.1),"wait 1.2")
def onit(): atc(); g.run("set %s CraneTrigger._floor.enabled true"%c,"call %s CraneTrigger.GrabEnter"%c,"wait 0.2",errors_ok=True)
show("trigger",tc(),"land",LAND)
g.run("tp 650 %.2f -700 270"%(LAND[1]+.2),"wait 1.2"); g.run("capture e2e-s28-crane",timeout=240); g.run("wait 1")
clock.make_state(r,"e2e-s28-cr",(650.0,LAND[1],-700.0),hands=True,start="manual"); e2e.segments(r.context(),F.spot("e2e-s28-go",660.0,LAND[1]+.1,-690.0)); g.run("wait 0.5")
def one(t,*l):
    global c
    c=S.nearest(r,"CraneTrigger",90)[0][0]; onit(); T_(); cs(t+" | on it"); mk=r.mark(); z=g.run(*l,timeout=300,errors_ok=True); fr_("   after"); show("  ",[v.error for v in z if v.error],errs(mk)[:3],tells(mk)); walk(); r.shot("k-"+t.replace(" ","")); fr_("   after the walk")
one("RESTART","restart e2e-s28-cr","wait 1"); one("Quick load","restore e2e-s28-crane","wait 1"); one("Go","go e2e-s28-go","wait 1")
c=S.nearest(r,"CraneTrigger",90)[0][0]; onit(); T_(); cs("taken again"); T_(); cs("let go by E")
sheet("k",["k-RESTART","k-Quickload","k-Go"],3,".png"); i=Image.open(r.folder/"k.jpg"); i.resize((1200,int(i.height*1200/i.width))).save("C:/ForestCopies/s28-k.jpg")
