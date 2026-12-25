"""Round 3 of the test plan (final-test-plan.md): what the report and the site say of a run. Played by
scripts/play-round.py, the run file alone, a local website the runs are sent to."""
import re

import e2e

NAME = "what the report says of a run"
FILES = "run"
START = "title"

END = "end = event crafted-bomb-timed"
_NEW = "version = 0\nstart = newgame\ncreative = any\nstatus = published\nclock = control\n"
SITE = {"zz-made": "name = ZZ Made\ndifficulty = any\n" + _NEW + END, "zz-two": "name = ZZ Two\ndifficulty = normal\n" + _NEW + END,
        "zz-wrong": "name = ZZ Wrong save\nversion = 0\nstart = hand\nspot = s-00000000aaa3\nstarthash = " + "ab" * 32 + "\nstatus = published\n" + END,
        "zz-none": "name = ZZ No save\nversion = 0\nstart = hand\nspot = s-00000000aaa4\nstarthash = " + "cd" * 32 + "\nstatus = published\n" + END}
SPOTS = {"s-00000000aaa3": "ForestOverlay segment 1\nexported = 2026-12-24 08:00:00\nplugin   = website\n\n[segment]\nid       = s-00000000aaa3\nname     = zz renamed\n"
                           "spawn    = 895.31 100.30 348.87 0.00 0.00\nstart    = event first-input\nend      = event end-button\n\n[startstate]\n"
                           "ForestOverlay savestate 1\nname = zz renamed\nlevel = ForestMain_v08\ndifficulty = Normal\ncreated = 2026-12-24 08:00:00\nplugin = 0.24.492\n"
                           "position = 0 0 0\ncave = 0\nstreaming = kept\nresume = bm90IGEgc2F2ZQ==\ndata = NOCOMPRESSIONQUJDRA==\n"}
SPAWN = "planecrashPos3"
ALLOWED = "static:PlayerPreferences AllowEnemiesCreative"
# what the spawner calls it, its kind in the log, the name a player knows (T-2329)
KINDS = (("male", "male", "Cannibal"), ("vags", "creepySpiderLady", "Virginia"), ("fat", "creepyFat", "Cowman"), ("baby", "creepyBaby", "Mutant baby"))
ERRORS = r"(?i)threw|exception|see the log|not available|null"


def run2(r):
    return r.shared("02_clean_run")


def shared(r):
    return r.shared("run_report")


def ask(r, what):
    run2(r).free(r)
    r.g.run("newrun " + what, timeout=240)
    r.until("the run of " + what, lambda: run2(r).running(r) and not run2(r).covered(r), 240)
    return run2(r).mode(r, "_attemptId")


def end(r):
    run2(r).craft(r, run2(r).BOMB)
    r.until("the run's end", lambda: r.g.get(e2e.PLUGIN, r.g.mod("runresults") + "._resultsOpen") == "True", 20)


# --- Creative and its enemies ------------------------------------------------------------------------


def creative(r):
    shared(r).sending(r)
    g = r.g
    r.undo("set %s %s" % (ALLOWED, g.get(*ALLOWED.split(" ")).lower()))
    for on in (True, False):
        word = "yes" if on else "no"
        g.run("set %s %s" % (ALLOWED, str(on).lower()))
        attempt = ask(r, "zz-made Creative " + SPAWN)
        g.run("wait 3")
        got = [run2(r).mode(r, "_report." + f) for f in ("Creative", "Difficulty", "CreativeEnemies")]
        r.read("Creative, Allow enemies %s: the report's Creative, difficulty, creativeenemies" % word, "True, Peaceful, " + word, got,
               lambda v: v == ["True", "Peaceful", word])
        flags = " ".join(e2e.parse_items(g.run("get %s %s.Ctx.Run.Flags" % (e2e.PLUGIN, g.mod("runmode")))[0].lines))
        r.read("its flags", "the test bridge's, no category mismatch", flags, lambda v: "bridge" in v and not re.search("(?i)difficulty|creative|category", v))
        end(r)
        said = shared(r).words(shared(r).on_site(r, attempt))
        note = "Enemies were on in Creative" in said
        r.read("its page on the site: the note on enemies", "there" if on else "not there", "there" if note else "not there" if said else None,
               lambda v: v == ("there" if on else "not there"))
        r.read("its page on the cheats", "off, apart from Creative's own", "off, apart from Creative's own" if "apart from the ones Creative" in said else said or None,
               lambda v: v.startswith("off, apart"))
    # one of the game's cheats on, which Creative doesn't turn on by itself: the page may not say they were off
    attempt = ask(r, "zz-two Normal " + SPAWN)
    r.cheats(GodMode=True)
    g.run("wait 3")
    end(r)
    said = shared(r).words(shared(r).on_site(r, attempt))
    r.read("a Normal run with god mode on: its page", "a cheat was on, never 'cheats were off'", said, lambda v: "A game cheat was on" in v and "cheats were off" not in v)


# --- moves -----------------------------------------------------------------------------------------


OPEN = ("set player Transform.position 650,95.3,-693", "wait 3")   # the meadow of the test spots: nothing can be built inside the plane


FAR_APART = ("650,95.3,-693", "428,79,-4", "733.1,76.6,631.8", "390,96.5,-701")   # open ground, over 250 m each from the last


def moves(r):
    shared(r).sending(r)
    g, me = r.g, shared(r).ME
    attempt = ask(r, "zz-two Normal " + SPAWN)
    r.cheats(GodMode=True, NoEnemies=True)
    mark = r.mark()
    # the game's own blast, then the pause menu in it: each frame of the menu adds a push
    g.run("call %s Stats.Explosion 5" % me, "wait 0.1", "press Esc", "wait 0.12", "call static:ForestOverlay.Game.MenuClose IfOpen", "wait 8")
    r.read("a blast with the pause menu opened in it, in the log", "Move seen: bomb-boost", "bomb-boost" if "Move seen: bomb-boost" in r.said(mark) else None,
           lambda v: v == "bomb-boost")
    mark = r.mark()
    g.run(*OPEN)
    g.run("axis Vertical -1 1", "wait 1.2", "call %s Create.CreateBuilding LeafShelter" % me, "wait 0.8", "press Build", "wait 1")
    build(r)
    x, y, z = e2e.parse_vec(g.get("player", "Transform.position"))
    # up at the runners' speed, from a building he touches (the launch is the script's: no logs are put in by hand)
    g.run("axis Vertical 1 1.5", "wait 1.4", *(["set player Rigidbody.velocity 0,62,0", "wait 0.02"] * 6 + ["wait 4"]))
    said = r.said(mark)
    seen = re.search(r"Move seen: (lift .*)", said)
    r.read("a launch at 62 m/s off a building, in the log", "lift ... log boost", seen.group(1) if seen else None, lambda v: "log boost" in v)
    r.by_hand("a real log boost at cave 6 in a run: 'Move seen: lift ... log boost' in the log, Lift out of a structure on the run's page (the launch here is the script's)")
    r.g.run("set player Transform.position %.1f,%.1f,%.1f" % (x, y + 1, z), "wait 1")
    mark = r.mark()
    fell(r)
    cut = "Game event: tree-cut" in r.said(mark)
    end(r)
    page = shared(r).on_site(r, attempt)
    down = " ".join(page.get("rundown") or [])
    r.read("the page's summary, All", "names the bomb boost", down or None, lambda v: "Bomb boost" in v)
    if cut:
        text = down + " " + str(page.get("events"))
        r.read("a tree was cut in that run: tree lines on the page", "none", len(re.findall("(?i)tree", text)), lambda v: v == 0)
    else:
        r.stop("the game told of no cut tree: a missing line proves nothing")


def trees(r, word, metres):
    """(handle, place) of the trees whose model's name holds `word`, the nearest first."""
    lines = r.g.run("type TreeHealth %d" % metres)[0].lines
    found = [(re.match(r"\s*(#-?\d+)", l), re.search(r"\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)", l)) for l in lines if word in l]
    return [(h.group(1), tuple(float(v) for v in at.groups())) for h, at in found if h and at]


def fell(r):
    """The nearest tree, cut down (docs/bridge.md *Chopping*: one hit brings the chopped model, four more fell it)."""
    whole = trees(r, "High", 60)
    if not whole:   # only a tree close by has its High model: beside one of the Mid ones first
        for _, at in trees(r, "Mid", 90)[:3]:
            r.g.run("set player Transform.position %.2f,%.2f,%.2f" % (at[0], at[1] + 1.2, at[2] - 5), "wait 3")
            whole = trees(r, "High", 20)
            if whole:
                break
    if not whole:
        r.stop("no tree near him")
    tree, at = whole[0]
    r.g.run("set player Transform.position %.2f,%.2f,%.2f" % (at[0], at[1] + 1.2, at[2] - 5), "wait 0.6", "call %s TreeHealth.Hit" % tree, "wait 0.6")
    left = sorted(trees(r, "Cut", 14), key=lambda t: e2e.dist(t[1], at))
    if not left:
        r.stop("the tree has no chopped model")
    r.g.run(*["call %s TreeHealth.Hit" % left[0][0]] * 4, errors_ok=True)
    r.g.run("wait 5")


def build(r):
    """The newest blueprint near him, finished."""
    found = re.findall(r"(?m)^\s*(#-?\d+)", "\n".join(r.g.run("type Craft_Structure 40")[0].lines))
    if not found:
        r.stop("no blueprint near him")
    r.g.run("call %s Craft_Structure.Build" % found[0], "wait 1")


# --- hits and buildings ------------------------------------------------------------------------------


def hits(r):
    s, g = shared(r), r.g
    s.sending(r)
    r.set("deaths", "_choiceCfg.Value", "GameDeath")
    attempt = ask(r, "zz-two Normal " + SPAWN)
    mark = r.mark()
    r.cheats(GodMode=False, NoEnemies=True)
    g.run(*OPEN)
    for name, press in (("Fire", True), ("LeafShelter", True), ("Fire", False)):   # two finished, one left as a blueprint
        g.run("axis Vertical -1 1.2", "wait 1.4", "call %s Create.CreateBuilding %s" % (s.ME, name), "wait 0.8", "press Build", "wait 1")
        if press:
            build(r)
    g.run("set static:Cheats NoEnemies false")
    for place, (kind, want, what) in zip(FAR_APART, KINDS):   # away from those called before
        g.run("set player Transform.position %s" % place, "wait 3")
        got = s.hit_by(r, kind, want)
        r.read("hit by %s: its kind in the log" % what, want, got, lambda v, want=want: want.lower() in v.lower())
    g.run("set static:Cheats NoEnemies true")
    if not run2(r).running(r):
        r.stop("the run ended before its end (a death?)")
    end(r)
    said = r.said(mark)
    r.read("the longest reading of the buildings in a frame, ms", "under 1", run2(r).number(said[said.find("Replay buildings:", said.find("placed or finished") - 60):], "ms at the most"),
           lambda v: v < 1)
    r.read("lines 'Replay: ... at' for the buildings", "3 placed and 2 built, or more", [len(re.findall(r"Replay: .* placed at", said)), len(re.findall(r"Replay: .* built at", said))],
           lambda v: v[0] >= 3 and v[1] >= 2)
    page = s.on_site(r, attempt)
    found = {}

    def saved():
        code, text = r.site.http("GET", "/api/attempts/%s/marks" % attempt, admin=True)
        found["there"] = code == 200 and '"buildings":[[' in text.replace(" ", "")
        return found["there"]
    r.until("the run itself on the site", saved, 60)
    got = s.marks(r, attempt)
    rows = ["%.0f s %s" % (e[0], e[2]) for e in got["events"] if e[1] == "hit"]
    names = [what for _, _, what in KINDS]
    r.read("the hits on the run's page, each with its time", "all of " + ", ".join(names) + ", no name of the game's", rows,
           lambda v: all(any(n in x for x in v) for n in names) and not re.search("creepy|regular|skinny", " ".join(v)))
    boxes = ["%s %s" % (b[2], b[1]) for b in got["buildings"]]
    built = {b[2] for b in got["buildings"] if b[1] == "built"}
    at = {tuple(b[3:6]) for b in got["buildings"] if b[1] == "built"}   # a finished one may keep its blueprint's row beside its own
    alone = [b for b in got["buildings"] if b[1] == "placed" and all(e2e.dist(b[3:6], p) > 0.5 for p in at)]
    r.read("the boxes on its map", "two kinds built, one blueprint that was never finished, each with a size", boxes,
           lambda v: len(built) >= 2 and len(alone) == 1 and all(min(b[7:10]) > 0 for b in got["buildings"]))
    code, text = r.site.http("GET", "/api/attempts/%s/log" % attempt, admin=True)
    marks = re.findall(r"(?m)^mark\|\d+\|(\d+)\|([^|]+)\|", text) if code == 200 else []
    r.read("the run marks in its log (T-0644)", "built-... twice, and the end at the run's final time (%s ms)" % page.get("finalTimerMs"), ["%s %s" % (n, t) for t, n in marks],
           lambda v: sum(n.startswith("built-") for _, n in marks) >= 2 and any(n == "crafted-bomb-timed" and abs(int(t) - page["finalTimerMs"]) <= 2 for t, n in marks))
    r.by_hand("a green run without the bridge (T-0047's will do): /api/attempts/<id>/marks.txt lists its marks (T-0644; the bridge's runs are never green)")
    r.by_hand("a wall of several pieces and a floor of 100 logs, laid by hand in a run: 'reading them took' under 1 ms, their boxes on the page (with T-2327-in-game.md 1)")


# --- words -----------------------------------------------------------------------------------------


def refusals(r):
    for cat, what in (("zz-wrong", "a run spot whose save is not the official one"), ("zz-none", "a run spot the site does not have")):
        run2(r).free(r)
        mark = r.mark()
        r.g.run("newrun " + cat, errors_ok=True)
        r.g.run("wait 3")
        r.look("PLAY on %s: RUN NOT STARTED with its reason in plain words" % what, r.shot("no-" + cat))
        said = r.said(mark)
        m = re.search(r"no official save: (.*)", said)
        r.read("the reason in the log", "plain words, no exception", m.group(1) if m else None, lambda v: not re.search(ERRORS, v))
        r.read("a run", "none", str(run2(r).is_open(r)), lambda v: v == "False")
        r.g.run("wait 5")


def rebound(r):
    keys = r.shared("06_timer")
    r.set("mainwindow", keys.binding(r, "run.startNewGame") + ".Entry.Value", "J")
    ask(r, "zz-two Normal " + SPAWN)
    r.g.run("wait 1", "call %s %s.AbortRun" % (e2e.PLUGIN, r.g.mod("runtimer")), "wait 0.6")
    r.read("the key on J: the line between two runs", "J STARTS A NEW RUN", run2(r).mode(r, "_codeSub.text"), lambda v: v == "J STARTS A NEW RUN")
    r.g.run("wait 6")   # the notice of the abort lies over the box until then
    r.look("that line in the code box, top centre", r.shot("rebound"), crop=run2(r).CODE)


LEFT = {"T-0543": "RUN NOT STARTED without the two checksums and clear of the timer card (pc-2026-12-25a-tester2)",
        "T-2329": "an older run, whose hits have no kind (T-2329-in-game.md 8, the practice file)"}

STEPS = [
    ("1", "Creative with Allow enemies on, off; a cheat on", ["T-0695", "T-0708", "T-0697"], creative, False),
    ("2", "a bomb boost, a launch off a building, a tree cut", ["T-0244", "T-0268"], moves, False),
    ("3", "hits by four kinds, three buildings, on the run's page", ["T-0644", "T-2329", "T-2328"], hits, False),
    ("4", "run spots that can't start", ["T-0543"], refusals, False),
    ("5", "the start key on another key", ["T-0262"], rebound, False),
]
