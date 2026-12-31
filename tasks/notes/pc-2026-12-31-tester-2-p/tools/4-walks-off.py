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
g.run("release all", "tab close", "select " + sid, "restart " + sid, timeout=300)
r.until("the wait", lambda: f.holding(g), 60)
g.run("wait 0.5", "axis Vertical 1 0.2", "wait 0.3", "release all")
for i in range(5):
    state("s3b %d" % i); pic("s3-axe-%d" % i)
