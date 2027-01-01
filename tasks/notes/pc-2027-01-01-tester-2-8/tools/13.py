# T-0953: a timed run with a cave entry and the game's own first death; the summary's loads and rows beside the log's Load timing and Spikes lines
r.step="12"; BB.clean(r); sid="e2e-58-perf2"; c14=r.shared("14_cave_doors"); TI="static:ForestOverlay.Game.FrameTimer"; was=g.get(TI,"SpikeMs"); r.undo("set %s SpikeMs %s"%(TI,was))
r.shared("run_report").sending(r); r.set("upload","_perfOn.Value","true"); show("address",g.get(e2e.PLUGIN,g.mod("upload")+"._url.Value"))
def cave(r,o):
    c14.walk_in(r); c14.through(r); o["in"]=S.number(g.run(S.elapsed(r))[0])
def die(r,o):
    o["die"]=S.number(g.run(S.elapsed(r))[0]); r.cheats(GodMode=False,NoEnemies=True); o["fell"]=[b.error or b.lines[:1] for b in g.run("call static:TheForest.Utils.LocalPlayer Stats.Fell","wait 1",errors_ok=True)]
    r.shot("dead"); g.run("wait 12",timeout=120); r.shot("dead12"); o["woke"]=S.number(g.run(S.elapsed(r))[0]); o["incave"]=c14.in_cave(r); r.cheats(GodMode=True,NoEnemies=True)
def first_(r,o): g.run("set %s SpikeMs 30"%TI,S.SPIKES)
k0=r.mark()
try: o=S.film(r,sid,[(1.5,first_,None),(0,cave,None),(0,("wait 2",),None),(0,die,None),(0,("wait 1",S.SPIKES),None)],state={"hands":True})
except Exception as e_: show("stopped",str(e_)[:300]); o=S.known(r,sid) or {}
show({q:o.get(q) for q in ("in","die","fell","woke","incave")})
tx=r.said(k0); open(str(r.folder/"perf-log.txt"),"w",encoding="utf-8").write(tx)
if S.lib(r).files(r).runs(sid):
    p_=[l for l in raw(sid) if l.startswith("perf")]; open(str(r.folder/"perf-rows.txt"),"w",encoding="utf-8").write("\n".join(p_)); show("\n".join(l[:150] for l in p_ if re.match(r"perf(\.(area|load|gc|burst|overflow|lost))?\|",l))); show("hitch rows",sum(l.startswith("perf.hitch") for l in p_))
g.run("set %s SpikeMs %s"%(TI,was))
import sqlite3
def site():
    db=sqlite3.connect((P.Path(r.site.data)/"forest.db").as_uri()+"?mode=ro",uri=True)
    try:
        i=db.execute("SELECT id FROM perf_summaries WHERE kind='run' ORDER BY id DESC LIMIT 1").fetchone()
        return i and (db.execute("SELECT count(*) FROM perf_hitches WHERE summary_id=?",i).fetchone(),[q for q in db.execute("SELECT name FROM sqlite_master WHERE name LIKE 'perf%'")])
    finally: db.close()
try: r.until("the send",lambda: re.search(r"Upload: [^\r\n]*e2e-58-perf2[^\r\n]*(sent packed|refused)",r.said(k0)),60)
except Exception as e_: show(str(e_)[:200])
show([l[-190:] for l in r.said(k0).splitlines() if "Upload:" in l][-6:]); show("site",site())
open(str(r.folder/"perf-log.txt"),"w",encoding="utf-8").write(r.said(k0))
