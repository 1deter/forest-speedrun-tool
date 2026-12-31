"""T-2805 in the game (tester-1, v0.24.532's gate; not kept): four stand-in categories on a local site."""
import re

import e2e

NAME = "categories on Normal or Hard"
FILES = "run"
START = "title"
END = "end = event crafted-bomb-timed"
_NEW = "version = 0\nstart = newgame\ncreative = any\nstatus = published\nclock = control\n"
_NO = _NEW.replace("creative = any", "creative = no")
SITE = {"zz-both": "name = ZZ Both\ndifficulty = normal, hard\n" + _NO + END,
        "zz-bomb": "name = ZZ Bomb\ndifficulty = any\n" + _NEW + END + "\nmove bomb-boost = banned\nrule = -No explosives glitch",
        "zz-hard": "name = ZZ Hard\ndifficulty = hard\n" + _NEW + END,
        "zz-made": "name = ZZ Made\ndifficulty = any\n" + _NEW + END}
SPAWN = "planecrashPos3"


def menus(r):
    m = r.shared("01_run_menus")
    m.SITE = SITE
    return m


def run2(r):
    return r.shared("02_clean_run")


def open_page(r, cid):
    m = menus(r)
    at = m.rows(r)[cid]
    m.call(r, "OpenCategory", "@%s::%s" % tuple(m.path(r, "_lrows[%d].Cat" % at).split(" ")))
    r.g.run("wait 1")


def pages(r):
    m = menus(r)
    m.undo_all(r)
    m.open_runs(r)
    m.rows(r)
    r.look("the list with the four", r.shot("list"))
    for cid in SITE:
        open_page(r, cid)
        got = [v for v in m.many(r, *["_diffItems[%d].Text" % i for i in range(7)]) if v]
        want = {"zz-both": ["Normal", "Hard"]}.get(cid)
        r.read(cid + ": offered", str(want or "see"), got, lambda v, w=want: w is None or [x.lower() for x in v] == [x.lower() for x in w])
        m.call(r, "_ddDiff.Open") if len(got) > 1 else None
        r.g.run("wait 0.4")
        r.look(cid + ": its page, the difficulty list open", r.shot("page-" + cid))
        r.g.run("call static:ForestOverlay.Core.Dropdown CloseAll", "wait 0.2")
        r.g.run("set %s true" % m.path(r, "_nav.RulesOpen"), "wait 0.5")
        rules = [v for v in m.many(r, *["_rulesC[%d].text" % i for i in range(16)]) if v]
        r.read(cid + ": its rules", "see", rules, lambda v: len(v) > 0)
        r.look(cid + ": RULES", r.shot("rules-" + cid))
        r.g.run("set %s false" % m.path(r, "_nav.RulesOpen"), "wait 0.2")


def refused(r):
    menus(r).open_runs(r)
    menus(r).rows(r)
    for cat, d in (("zz-both", "Peaceful"), ("zz-both", "Creative"), ("zz-hard", "Normal")):
        b = r.g.run("newrun %s %s %s" % (cat, d, SPAWN), errors_ok=True, timeout=60)[0]
        r.read("%s on %s" % (cat, d), "refused", str(b.error or " | ".join(b.lines))[:200], lambda v: "allow" in v)


def started(r, cat, d):
    m, two = menus(r), run2(r)
    two.free(r)
    if not m.in_play(r):
        m.open_runs(r)
        m.rows(r)
    mark = r.mark()
    r.g.run("newrun %s %s %s" % (cat, d, SPAWN), timeout=240)
    r.until("the run", lambda: two.running(r) and not two.covered(r), 240)
    r.g.run("wait 3")
    got = [two.mode(r, "_report." + f) for f in ("Difficulty", "Creative")] + [two.mode(r, "PickedCategory.Id")]
    r.read("%s started on %s: the report's difficulty, creative, category" % (cat, d), d, got, lambda v: v == [d, "False", cat])
    b = r.g.run("get static:TheForest.Utils.Scene.GameSetup.Difficulty", "get static:TheForest.Utils.Settings.GameSettings Ai", "get static:GameSetup Difficulty", "get static:TheForest.Commons.Enums.GameSetup Difficulty", errors_ok=True)
    print([str(q.error or q.lines)[:160] for q in b])
    flags = " ".join(e2e.parse_items(r.g.run("get %s %s.Ctx.Run.Flags" % (e2e.PLUGIN, r.g.mod("runmode")))[0].lines))
    r.read("its flags", "no category mismatch", flags, lambda v: "bridge" in v and not re.search("(?i)difficulty|creative|category", v))
    r.look("the run on " + d, r.shot("run-%s-%s" % (cat, d)))
    bad = [l[:240] for l in r.said(mark).splitlines() if re.search(r"\[(Error|Warning)|Exception|not found", l) and "Bridge #" not in l]
    print("BAD", bad)
    r.read("new errors, exceptions", "none", len([l for l in bad if re.search(r"\[Error|Exception", l)]), lambda v: v == 0)


STEPS = [
    ("1", "the four pages and their rules", (), pages, False),
    ("2", "what is not allowed is refused", (), refused, False),
    ("3", "zz-both on Normal", (), lambda r: started(r, "zz-both", "Normal"), False),
    ("4", "zz-both on Hard", (), lambda r: started(r, "zz-both", "Hard"), False),
    ("5", "zz-bomb on Normal", (), lambda r: started(r, "zz-bomb", "Normal"), False),
    ("6", "zz-hard on Hard", (), lambda r: started(r, "zz-hard", "Hard"), False),
    ("7", "zz-made on Peaceful", (), lambda r: started(r, "zz-made", "Peaceful"), False),
]
