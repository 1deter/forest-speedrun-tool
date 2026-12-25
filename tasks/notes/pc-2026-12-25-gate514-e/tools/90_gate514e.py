"""Gate of v0.24.514, what was left (tasks/notes/T-2116.md): the run file alone, a hit before and after RESTART of a run
spot; `open views`; key caps at 1024x768; a run spot the site does not have, and the site closed. The feature box: both files."""
import subprocess
import sys
import time
import importlib.util
from pathlib import Path

import e2e


def _file(name):
    s = importlib.util.spec_from_file_location("g_" + name, str(Path(__file__).with_name(name + ".py")))
    m = importlib.util.module_from_spec(s)
    s.loader.exec_module(m)
    return m


R3, R4 = _file("03_report"), _file("04_saves_deaths")
NAME, FILES, START, PRACTICE = "gate 514, the rest", "run", "title", ("4",)
SITE = {"zz-save": R4.SITE["zz-save"], "zz-none": R3.SITE["zz-none"]}
SPOTS = R4.SPOTS
ME = "static:TheForest.Utils.LocalPlayer"
T0, HP = "get static:UnityEngine.Time realtimeSinceStartup", "get %s Stats.Health" % ME
num = lambda b: float(e2e.parse_value(b.lines[0]))


def menus(r):
    return r.shared("01_run_menus")


def real(*a):
    x = subprocess.run([sys.executable, str(e2e.ROOT / "scripts" / "sendinput.py")] + list(a), capture_output=True, text=True, cwd=str(e2e.ROOT))
    print("input", a, x.returncode, (x.stdout + x.stderr)[-200:], flush=True)


def state(r):
    g = r.g
    return "clock %s, scale %s, god %s, no enemies %s, armour %s" % (R4.clock(r), g.get("static:UnityEngine.Time", "timeScale"), g.get("static:Cheats", "GodMode"),
                                                                     g.get("static:Cheats", "NoEnemies"), g.get(ME, "Stats.Armor"))


def by_enemy(r, tag, control):
    """One cannibal beside him: health right before and right after its first hit."""
    g, c, rr = r.g, r.shared("05_clock_start"), r.shared("run_report")
    mark, end, came = r.log.mark(), time.time() + 75, 0
    print(tag, "|", state(r), flush=True)
    first = got = None
    while time.time() < end and got is None:
        if time.time() - came > 14:
            rr.spawn(r, "male", 3)
            came = time.time()
        b = g.run(*(c.angry(g) + [T0, HP] * 12), errors_ok=True)[-24:]
        for i in range(0, 24, 2):
            t, h = num(b[i]), num(b[i + 1])
            if first is not None and h < first[1] - 0.5:
                got = (t, h, first[1])
                break
            first = (t, h)
    r.shot(tag.replace(" ", "-"))
    said = r.said(mark)
    print(tag, "log:", [l[:200] for l in said.splitlines() if "hit-by-enemy" in l or "Deaths:" in l or "xception" in l], flush=True)
    r.read(tag + ": health before and after a cannibal's hit, seconds since he had control", "it falls", None if got is None else [round(got[2], 1), round(got[1], 1), round(got[0] - control, 1)],
           lambda v: v[1] < v[0])
    r.read(tag + ": the log names the hit", "hit-by-enemy", "hit-by-enemy" if "hit-by-enemy" in said else "none", lambda v: v == "hit-by-enemy")


def by_call(r, tag):
    b = r.g.run(HP, "call player PlayerStats.Hit 9 true Physical", "wait 0.2", HP, errors_ok=True)
    r.read(tag + ": health before and after the game's own Hit of 9, called", "it falls", [round(num(b[0]), 1), round(num(b[-1]), 1)], lambda v: v[1] < v[0] - 0.5)


def by_page(r):
    hits(r, ("RESTART RUN on the Runs page",))


def hits(r, ways=("PLAY", "RESTART by F7", "RESTART by F7, moved first")):
    g = r.g
    r.set("deaths", "_choiceCfg.Value", "GameDeath")
    menus(r).undo_all(r)
    r.cheats(GodMode=False, NoEnemies=False)
    R4.play(r)
    for how in ways:
        n = R4.run2(r).attempt(r)
        if how != "PLAY":
            if "page" in how:
                menus(r).open_runs(r)
                r.shot("restart-page")
                menus(r).call(r, "PlayNow", "round")
                if menus(r).tab(r, "_nav.WarnOpen") == "True":
                    r.shot("restart-warn")
                    menus(r).call(r, "PlayAnyway", "round")
            else:
                real("key", "0", "41", "3")   # past 30 s the key wants a hold
            end = time.time() + 60
            while not (R4.run2(r).attempt(r) > n and R4.run2(r).is_open(r) and e2e.in_game(g) and not R4.run2(r).loading(r)):
                if time.time() > end:
                    r.stop("no new attempt after " + how)
                time.sleep(.1)
        r.cheats(GodMode=False, NoEnemies=False)
        control = num(g.run(T0)[0])
        r.read(how + ": official run open, its number", "above %d" % (n if how != "PLAY" else 0), [R4.run2(r).is_open(r), R4.run2(r).attempt(r)], lambda v: v[0])
        if "moved" in how or how == "PLAY":
            g.run("axis Vertical 1 0.3", "wait 0.4")
        by_call(r, how)   # at once, on the health the save gives him (28)
        g.run(*r.shared("run_report").HEAL)
        g.run(*R3.OPEN)   # open ground: in the plane a cannibal took 49 s to reach him
        by_enemy(r, how, control)
        g.run("set static:Cheats NoEnemies true", *r.shared("run_report").HEAL)   # he lives to the next RESTART
        r.read(how + ": the run after it", "still open", R4.run2(r).is_open(r), lambda v: v)
    flags = " ".join(e2e.parse_items(g.run("get %s %s.Ctx.Run.Flags" % (e2e.PLUGIN, g.mod("runmode")))[0].lines))
    print("run flags:", flags, flush=True)
    e2e.to_title(r.context())


def caps(r, name, what):
    p = r.shared("pages")
    path = r.folder / (name + ".tsv")
    r.g.run("call %s Arm" % p.PROBE, "wait 0.4", 'call %s Save "%s"' % (p.PROBE, path.as_posix()), "wait 0.1")
    f = p.M.read(path)
    keys = sorted({"%s %.1f" % (x.text.strip(), x.size) for x, _ in f.texts() if p.M.KEY.match(x.text.strip())})
    print(what, "keys:", keys, "| small:", p.M.small(f), flush=True)
    r.look(what, r.shot(name))
    r.read(what + ": its keys, px", "each 10.95 or more", keys or None, lambda v: all(float(k.rsplit(" ", 1)[1]) >= 10.95 for k in v))


def pages(r):
    m, g = menus(r), r.g
    m.undo_all(r)
    s = m.typed(r, "open views ")
    r.read("run file alone, `open views `: what is offered", "world alone", [x[0] for x in s["rows"]], lambda v: "world" in " ".join(v).lower() and "replay" not in " ".join(v).lower() and "lines" not in " ".join(v).lower())
    for w in ("world", "run lines", "replay"):
        g.run("tab close", "wait 0.3", errors_ok=True)
        s = m.typed(r, "open views " + w, enter=True)
        print("open views", w, s, flush=True)
        r.look("`open views %s`: faults %d, can run %s" % (w, s["faults"], s["runs"]), r.shot("views-" + w.replace(" ", "")))
    for w, h in ((1024, 768), (1920, 1080)):
        r.window(w, h)
        z = "%d-" % h
        m.open_runs(r)
        m.call(r, "GoToList")
        caps(r, z + "list", "%d: the Runs list" % h)
        at = {}

        def there():
            at.update({c: i for i, c in enumerate(m.many(r, *["_lrows[%d].Cat.Id" % i for i in range(8)])) if c})
            return "zz-save" in at
        r.until("the list", there, 40)
        m.call(r, "OpenCategory", "@%s::%s" % tuple(m.path(r, "_lrows[%d].Cat" % at["zz-save"]).split(" ")))
        caps(r, z + "page", "%d: a category's page" % h)
        g.run("set %s true" % m.path(r, "_nav.RulesOpen"), "wait 0.4")
        caps(r, z + "rules", "%d: RULES" % h)
        g.run("set %s false" % m.path(r, "_nav.RulesOpen"))
        g.run("set %s true" % m.path(r, "_nav.WarnOpen"), "wait 0.8")
        caps(r, z + "warn", "%d: the not-valid box" % h)
        m.call(r, "KeyBack")
        g.run("tab close", "wait 0.3")
        m.typed(r, "open settings keys", enter=True)
        g.run('call %s %s.Ask "RESET ALL KEYS?" "Every key goes back to its first one." "RESET" null' % (e2e.PLUGIN, g.mod("settings")), "wait 0.6")
        caps(r, z + "sure", "%d: a sure-box in Settings" % h)
        g.run("call %s %s._ask.Back" % (e2e.PLUGIN, g.mod("settings")), "wait 0.3")
        g.run("tab close", "wait 0.3")
    r.set("upload", "_asked.Value", "false")
    r.window(1024, 768)
    g.run("tab Settings", "wait 0.8", errors_ok=True)
    caps(r, "768-send", "768: the send question")


def absent(r):
    R3.refusals_one = None
    for cat, tag, want in (("zz-none", "none", "the site does not have this run spot"), ("zz-none", "closed", "the site did not answer, try again")):
        R4.run2(r).free(r)
        if tag == "closed":
            r.site.server.shutdown()
            r.site.server.server_close()
            r.site.server = None
        mark = r.mark()
        r.g.run("newrun " + cat, errors_ok=True)
        r.g.run("wait 3")
        text = [r.g.get(e2e.PLUGIN, "OverlayPlugin._notice." + f) for f in ("_title", "_text")] if tag == "x" else None
        r.look("the notice, site %s: '%s'" % (tag, want), r.shot("no-" + tag))
        r.read("log, site " + tag, "no official save", [l.split("] ", 1)[-1][:260] for l in r.said(mark).splitlines() if "no official save" in l or "xception" in l] or None, lambda v: "no official save" in v[0])
        r.read("a run", "none", str(R4.run2(r).is_open(r)), lambda v: v == "False")
        r.g.run("wait 6")


def absent_in_play(r):
    R4.play(r)
    r.g.run("axis Vertical 1 0.3", "wait 1")
    absent(r)


def feature(r):
    r.shared("pages")
    path = "%s OverlayPlugin._host._ctx.Features._asked.Value" % e2e.PLUGIN
    path = "%s %s.Ctx.Features._asked.Value" % (e2e.PLUGIN, r.g.mod("mainwindow"))
    old = r.g.get(*path.split(" ")).lower()
    r.undo("set %s %s" % (path, old))
    for w, h in ((1024, 768), (1920, 1080)):
        r.window(w, h)
        r.g.run("set %s false" % path, "tab Practice", "wait 0.8", errors_ok=True)
        caps(r, "%d-feature" % h, "%d: the feature box" % h)


STEPS = [
    ("1", "a hit hurts, before and after RESTART", ["T-2513"], hits, False),
    ("1p", "the same after RESTART RUN on the Runs page", ["T-2513"], by_page, False),
    ("2", "open views; caps", ["T-2558"], pages, False),
    ("3", "a run spot the site lacks; the site closed", ["T-2562"], absent, False),
    ("3p", "the same over the timer card and the code box", ["T-2562"], absent_in_play, False),
    ("4", "the feature box's caps", ["T-2559"], feature, False),
]
