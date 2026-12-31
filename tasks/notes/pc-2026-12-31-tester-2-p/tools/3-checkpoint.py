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
r.cheats(GodMode=True, NoEnemies=True); y = c.on_place(r)
r.set("practicerun", "_cpCapture.Value", "true")
c.make_state(r, sid, (f.X, y, f.Z), hands=True)
check = "check    = box 643 %.2f %.2f 0.2 20 20\nsplit    = Part 1" % (y, f.Z)
e2e.segments(r.context(), c.ends(f.spot(sid, f.X, y + 0.1, f.Z, end=618, more=check)))
END = "tp 618 %.2f %.2f 270" % (y + 0.2, f.Z)
def go(stall):
    g.run("release all", "tab close", "select " + sid, "restart " + sid, timeout=300)
    r.until("the wait", lambda: f.holding(g), 60)
    g.run("wait 0.5", "axis Vertical 1 0.4", "wait 0.6", "wait %.1f" % stall)
go(2.5)
g.run("axis Vertical 1 4", "wait 4.2", "release all")
show("run 1 before the end", g.pos()); g.run(END, "wait 0.3")
r.until("finish 1", lambda: f.card(g), 10); g.run("wait 5")
show("\n".join(figure_lines(mark))); mark = r.mark()
go(0); state("run 2, just begun, he stands still")      # step 3 once more: the ghost walks off with the axe
g.run("axis Vertical 1 4", "wait 4.2", "release all")
show("run 2 before the end", g.pos(), "states:", [str(p.name) for p in (e2e.CONFIG / "savestates").rglob(sid + "*")])
g.run(END, "wait 0.3", s.elapsed(r), "call %s.RestartFromCheckpointKey" % R, "wait 0.1", timeout=200)
r.until("the restart from the checkpoint", lambda: g.get(e2e.PLUGIN, g.mod("practicerun") + "._cpRestoring") == "False", 60)
state("just back"); show("place", g.pos(), "holding", f.holding(g), "resumed from", g.get(e2e.PLUGIN, g.mod("practicerun") + "._timer.Run.ResumedFrom"))
if f.holding(g): g.run("axis Vertical 1 0.1", "wait 0.2", "release all")
for i in range(5):
    state("s4 %d" % i); pic("s4-%d" % i)
show("\n".join(figure_lines(mark)))
show("\n".join(re.findall(r"[^\r\n]*(?:heckpoint|new best)[^\r\n]*", r.said(mark))[-8:]))
