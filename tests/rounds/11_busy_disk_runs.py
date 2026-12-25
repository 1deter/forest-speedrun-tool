"""Round 11 of the test plan (final-test-plan.md): runs, paint, pins and website spots on a busy or damaged disk (T-1381).
Played by scripts/play-round.py on a local website; the overlay's folder comes back whole afterwards."""
import re
import time

import e2e

NAME = "runs, paint and pins on a busy disk"
FILES = "both"
START = "title"
SITE = {}
ONLINE = {"s-00000000ab%02d" % i: "zz online %d" % i for i in (1, 2, 3)}
SPOTS = {sid: "ForestOverlay segment 1\nexported = 2026-12-24 08:00:00\nplugin   = website\n\n[segment]\nid       = %s\nname     = %s\ncategory = Website\n"
              "spawn    = 650.00 95.15 -693.00 270.00 0.00\nstart    = event first-input\nend      = box 638 95.05 -693.00 3 60 60\n" % (sid, name)
         for sid, name in ONLINE.items()}
A, B, RUNS, CUT = "e2e-r11-a", "e2e-r11-b", "e2e-r11-runs", "e2e-r11-cut"


def files(r):
    return r.shared("files")


def first(r):
    return r.load("08_first_move")


def world(r):
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)
    r.cheats(GodMode=True, NoEnemies=True)
    return r.shared("05_clock_start").on_place(r)


# --- the free timer ----------------------------------------------------------------------------------


def drift(r):
    """Its sum is set to two hours first: a sum that rounds each frame is off there by seconds a minute at 144 fps."""
    g, free = r.g, r.g.mod("runtimer") + ".Free."
    rate = g.get("static:UnityEngine.Application", "targetFrameRate")
    sync = g.get("static:UnityEngine.QualitySettings", "vSyncCount")
    r.undo("set static:UnityEngine.Application targetFrameRate " + rate, "set static:UnityEngine.QualitySettings vSyncCount " + sync)
    r.undo("call %s %sReset" % (e2e.PLUGIN, free))
    g.run("set static:UnityEngine.QualitySettings vSyncCount 0", "set static:UnityEngine.Application targetFrameRate 144",
          "call %s %sReset" % (e2e.PLUGIN, free), "call %s %sStartStop" % (e2e.PLUGIN, free), "set %s %s_elapsed 7200" % (e2e.PLUGIN, free))
    both = ["get static:UnityEngine.Time realtimeSinceStartup", "get %s %sElapsed" % (e2e.PLUGIN, free), "get static:UnityEngine.Time frameCount"]

    def now():
        return [first(r).number(b) for b in g.run(*both)]
    a = now()
    if a[1] < 7200:
        r.stop("the free timer could not be set to two hours (it reads %s)" % a[1])
    end = time.time() + 90
    while time.time() < end:   # the game puts its own cap of 60 back at the title screen
        g.run("set static:UnityEngine.Application targetFrameRate 144")
        time.sleep(3)
    b = now()
    frames = (b[2] - a[2]) / (b[0] - a[0])
    if frames < 100:
        r.stop("%.0f frames a second: the fault shows at 100 and more" % frames)
    r.read("the free timer past two hours, 90 s at %.0f frames a second: seconds off the real clock" % frames, "0.1 at the most", round(b[1] - a[1] - (b[0] - a[0]), 3),
           lambda v: abs(v) <= 0.1)


# --- saved runs ----------------------------------------------------------------------------------------


def damaged(r):
    """One saved run full of zeros: the others are still sent. And what a send leaves in its folders."""
    x, g = files(r), r.g
    y = world(r)
    e2e.segments(r.context(), first(r).spot(RUNS, first(r).X, y + 0.1, first(r).Z))
    x.finished(r, RUNS, 5)
    found = x.runs(RUNS)
    if len(found) != 5:
        r.stop("%d saved runs of 5: %s" % (len(found), [p.name for p in found]))
    r.restart_game(lambda: found[1].write_bytes(bytes(found[1].stat().st_size)))
    r.shared("run_report").sending(r)
    mark = r.mark()
    news = lambda: [int(n) for n in re.findall(r"Upload: [^\r\n]* -> (\d+) new, \d+ already on the site", r.said(mark))]
    g.run("select " + RUNS, "wait 0.5", 'call %s "@%s"' % (x.practice(r, "UploadSaved"), x.practice(r, "_selected").replace(" ", "::")), "wait 1")
    r.read("five saved runs, the second oldest damaged, sent: what the page says", "4 runs", x.get(r, "practice", "_shareStatus.text"), lambda v: re.search(r"\b4\b", v))
    r.until("the send of four runs", lambda: sum(news()) >= 4 or re.search(r"Upload: [^\r\n]* refused", r.said(mark)), 90)
    r.read("new runs the local site took, by its answers", "4", sum(news()), lambda v: v == 4)
    r.read(".tmp and .bak files left in uploads", "none", ", ".join(x.leftovers(e2e.CONFIG / "uploads")) or "none", lambda v: v == "none")
    world(r)
    mark = r.mark()
    x.finished(r, RUNS)
    r.until("the send of the next run", lambda: sum(news()) >= 1, 90)
    r.read("a run finished with sending on: files left in uploads/pending", "0", len(list((e2e.CONFIG / "uploads" / "pending").glob("*.*"))), lambda v: v == 0)
    r.by_hand("an official attempt with sending on: round 3 sends some; after it uploads/attempts holds no .tmp")


def pinned(r):
    """The pins could not be read at a finish: no recording is dropped then."""
    x, g = files(r), r.g
    y = world(r)
    sid = "e2e-r11-pins"
    e2e.segments(r.context(), first(r).spot(sid, first(r).X, y + 0.1, first(r).Z))
    x.finished(r, sid)
    path = lambda module, field: "%s::%s.%s" % (e2e.PLUGIN, g.mod(module), field)
    b = g.run('call %s %s.SetPinned "@%s" "@%s" true' % (e2e.PLUGIN, g.mod("practicerun"), path("practice", "_selected"), path("runtimer", "Attempts[0]")))[0]
    pins = x.runs_folder(sid) / "pinned.txt"
    if not pins.exists():
        r.stop("the first run was not pinned: %s" % b.lines)
    kept, told = pins.read_bytes(), "Practice recordings: dropped"
    x.finished(r, sid, 6)
    with x.Held(pins):
        mark = r.mark()
        x.finished(r, sid)
        said = r.said(mark)
    r.read("the eighth finish with the pins' file held: the log", "Could not read the pinned attempts; no '%s'" % told,
           ["Could not read the pinned attempts" in said, told in said], lambda v: v == [True, False])
    mark = r.mark()
    x.finished(r, sid)
    r.read("the next finish, the file free: the log; the pins as they were", "'%s', True" % told, [told in r.said(mark), pins.read_bytes() == kept], lambda v: v == [True, True])
    g.run("tab practice", "wait 0.3", "set %s Local" % x.practice(r, "_page"), "select " + sid, "wait 0.2", "set %s Times" % x.practice(r, "_view"), "wait 0.6")
    r.look("TIMES of the spot: the pinned run (yellow dot) is there and has its recording", r.shot("pinned"))


def cut_short(r):
    """The window closed in a timed run."""
    x, g, f = files(r), r.g, first(r)
    y = world(r)
    e2e.segments(r.context(), f.spot(CUT, f.X, y + 0.1, f.Z, end=560, more="check    = box 647 %.2f %.2f 0.2 20 20\nsplit    = Cut" % (y, f.Z)))
    g.run("tab close", "select " + CUT, "restart " + CUT, "wait 0.5", "axis Vertical 1 2", "wait 2.2", timeout=200)
    state = [g.get(e2e.PLUGIN, g.mod("runtimer") + ".Run." + n) for n in ("Recorder.State", "Splits.Count")]
    if state != ["Running", "1"]:
        r.stop("the run is not past its checkpoint: %s" % state)
    e2e.segments(r.context(), "# kept for the next start")
    said = []
    r.restart_game(lambda: said.append(e2e.LOG.read_text(encoding="utf-8", errors="replace")))
    m = re.findall(r"unfinished after [^\r\n]*", said[0])
    r.read("the window closed after the first checkpoint: the log's last word on the run", "unfinished after ... (the game closed, 1 split(s) reached)", m[-1] if m else None,
           lambda v: "the game closed" in v and "1 split" in v)
    g.run("tab practice", "wait 0.3", "set %s Local" % x.practice(r, "_page"), "select " + CUT, "wait 0.2", "set %s Times" % x.practice(r, "_view"), "wait 0.6")
    r.look("the next start, TIMES > ALL: a grey line for that run", r.shot("unfinished"))


# --- website spots and paint -------------------------------------------------------------------------


def online(r):
    x, g = files(r), r.g
    web = e2e.CONFIG / "segments" / "website.txt"
    entry = lambda i: '"@%s::%s.WebSpots[%d]"' % (e2e.PLUGIN, g.mod("community"), i)

    def listed():
        g.run("call %s %s.WebEnsureFresh" % (e2e.PLUGIN, g.mod("community")))
        return x.get(r, "community", "WebSpots.Count") == "3"

    def do(method, i):
        r.until("the website's answer", lambda: x.get(r, "community", "WebBusy") == "False", 20)
        g.run("call %s %s.%s %s" % (e2e.PLUGIN, g.mod("community"), method, entry(i)), "wait 0.5")
        r.until("the end of " + method, lambda: x.get(r, "community", "WebBusy") == "False", 20)
        g.run("wait 1")
    r.until("the website's three spots", listed, 40)
    ids = [x.get(r, "community", "WebSpots[%d].Spot.Id" % i).strip('"') for i in range(3)]
    if sorted(ids) != sorted(ONLINE):
        r.stop("the list holds other spots: %s" % ids)
    for n, (method, i, want) in enumerate((("WebAdd", 0, ids[:1]), ("WebAdd", 1, ids[:2]), ("WebAdd", 2, ids), ("WebRemove", 1, [ids[0], ids[2]]))):
        do(method, i)
        r.read("%d: %s %s: the spots in the list, in the file" % (n + 1, "download" if method == "WebAdd" else "remove", ids[i]), "%d, %d" % (len(want), len(want)),
               [x.in_list(r, *ids), x.in_file(web, *ids)], lambda v: sorted(v[0]) == sorted(v[1]) == sorted(want))
    r.read(".tmp and .bak files in segments", "none", ", ".join(x.leftovers(x.SEGMENTS)) or "none", lambda v: v == "none")
    r.restart_game()
    r.read("the game started again: the spots in the list", "%s, %s" % (ids[0], ids[2]), x.in_list(r, *ids) or None, lambda v: sorted(v) == sorted([ids[0], ids[2]]))


def paint(r):
    """Dots by the brush's own methods; the file held while its spot is picked."""
    x, g = files(r), r.g
    y = world(r)
    f = first(r)
    e2e.segments(r.context(), f.spot(A, f.X, y + 0.1, f.Z) + f.spot(B, f.X, y + 0.1, f.Z))
    brush = lambda name: "%s %s.%s" % (e2e.PLUGIN, g.mod("paint"), name)
    dots = lambda: int(x.get(r, "paint", "_spotSet.Count") or -1)

    def dot(n):
        g.run("call %s 1 0.05" % brush("_spotSet.BeginStroke"), "call %s %.2f,%.2f,%.2f 0,1,0" % (brush("_spotSet.AddPoint"), f.X - n, y, f.Z), "call " + brush("_spotSet.EndStroke"),
              "call " + brush("Save"), "wait 0.2")
    g.run("tab close", "select " + A, "wait 0.5")
    dot(2)
    dot(3)
    held = sorted((e2e.CONFIG / "paint").glob("*%s*" % A))
    if dots() < 2 or not held:
        r.stop("the paint of the spot is not on disk (%d dots)" % dots())
    was, bytes_ = dots(), held[0].read_bytes()
    g.run("select " + B, "wait 0.5")
    with x.Held(held[0]):
        g.run("select " + A, "wait 0.5")
        empty = dots()
        dot(4)
        r.read("its file held as the spot is picked, then a stroke: dots before it; the notice", "0, PAINT NOT SAVED", [empty, x.notice(r, "PAINT NOT SAVED")], lambda v: v == [0, True])
        r.look("PAINT NOT SAVED with its reason", r.shot("paint"), crop=(0.25, 0.0, 0.75, 0.4))
    g.run("select " + B, "wait 0.5", "select " + A, "wait 0.5")
    r.read("the file free, another spot and back: dots; the file", "%d, as it was" % was, [dots(), held[0].read_bytes() == bytes_], lambda v: v == [was, True])


STEPS = [
    ("1", "the free timer past two hours", ["T-1381"], drift, False),
    ("2", "downloaded website spots", ["T-1381"], online, False),
    ("3", "a damaged saved run, and what a send leaves", ["T-1381"], damaged, False),
    ("4", "the pins' file held at a finish", ["T-1381"], pinned, False),
    ("5", "a spot's paint file held", ["T-1381"], paint, False),
    ("6", "the window closed in a timed run", ["T-1381"], cut_short, False),
]
