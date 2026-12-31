import re
s = r.shared("side_by_side"); f = r.load("08_first_move"); x = r.shared("files"); c = r.shared("05_clock_start")
R = "%s %s" % (e2e.PLUGIN, g.mod("practicerun"))
FIELDS = ["_figureShown", "_figureNear", "_armsHeldIdx", "_armsBare", "_armsParts.Left", "_armsParts.Waits"]
def state(what):
    """The clock, then the figure's fields, all read in one queue."""
    got = g.run(s.elapsed(r), *["get %s.%s" % (R, n) for n in FIELDS], errors_ok=True)
    show(what, "clock", s.value(got[0]), " ".join("%s=%s" % (n, s.value(b_)) for n, b_ in zip(FIELDS, got[1:])))
def figure_lines(mark):
    return re.findall(r"[^\r\n]*(?:Ghost's figure|Finish frame|Finish memory)[^\r\n]*", r.said(mark))
sid = "e2e-t1234-cp"; mark = r.mark()
r.cheats(GodMode=True, NoEnemies=True)
r.set("practicerun", "_cpCapture.Value", "true")
for h, _ in c.cannibals(g):
    g.run("destroy " + h, errors_ok=True)
g.run("wait 1"); show("enemies left near", c.cannibals(g))
def go():
    g.run("release all", "tab close", "select " + sid, "restart " + sid, timeout=300)
    r.until("the wait", lambda: f.holding(g), 60)
def seen(name, *lines):
    got = r.shot_after(name, *lines, s.elapsed(r), *["get %s.%s" % (R, n) for n in FIELDS])
    show(name, [s.value(q) for q in got[-1 - len(FIELDS):]])
y = 95.05
SIDE = lambda px: "tp %.1f %.2f -686.5 180" % (px, y + 0.2)
go()          # step 3 on a spot whose ghost walks with the axe
seen("s3-side-a", "wait 0.5", "axis Vertical 1 0.1", "wait 0.1", SIDE(646), "wait 0.6")
seen("s3-side-b", SIDE(638), "wait 0.1")
go()          # a new best, then the checkpoint key at once
g.run("wait 0.5", "axis Vertical 1 4", "wait 3.8", "release all")
show("before the end", g.pos())
g.run("tp 618 %.2f %.2f 270" % (y + 0.2, f.Z), "wait 0.3", s.elapsed(r), "call %s.RestartFromCheckpointKey" % R, "wait 0.1", timeout=200)
r.until("the restart from the checkpoint", lambda: g.get(e2e.PLUGIN, g.mod("practicerun") + "._cpRestoring") == "False", 60)
state("just back")
seen("s4-side-a", "axis Vertical 1 0.1", "wait 0.1", SIDE(637), "wait 0.7")
seen("s4-side-b", SIDE(632), "wait 0.05")
show("\n".join(figure_lines(mark)))
show("\n".join(re.findall(r"[^\r\n]*(?:resumed from|the run recorded|new best|finished)[^\r\n]*", r.said(mark))[-8:]))
