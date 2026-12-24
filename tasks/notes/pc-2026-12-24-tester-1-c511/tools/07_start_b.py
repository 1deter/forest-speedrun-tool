"""v0.24.511's start B, gates 5 and 6 (tasks/notes/T-2110.md): T-2521 steps 1 to 5 and T-2520 steps 1 to 5."""
import re
import time

import e2e

NAME = "v0.24.511 start B"
FILES = "both"
LP = "static:TheForest.Utils.LocalPlayer"
WIDE = (0.31, 0.08, 0.8, 0.6)
SHOES, SUIT = "199", "299"
HELD = "call %s OverlayPlugin._host._modules[savestates]._bridge.HeldIds" % e2e.PLUGIN.split()[0]


def six(r):
    return r.shared("06_timer")


def five(r):
    return r.shared("05_clock_start")


def card(r, rows=6, cols=5):
    """headline, load value, best possible, the cells by row"""
    p = "%s %s." % (e2e.PLUGIN, r.g.mod("runresults"))
    b = r.g.run("get %s_resHeadline.text" % p, "get %s_resLoadValue.text" % p, "get %s_resLineValues[0].text" % p,
                *["get %s_resCells[%d].text" % (p, i) for i in range(rows * cols)], errors_ok=True)
    v = [e2e.parse_value(x.lines[0]).strip('"') if x.lines and not x.error else "-" for x in b]
    return v[:3] + [" ".join(v[3 + i * cols:3 + (i + 1) * cols]) for i in range(rows)]


def nums(r, target, path, n):
    b = r.g.run(*["get %s %s[%d]" % (target, path, i) for i in range(n)])
    return [float(e2e.parse_value(x.lines[0])) for x in b]


def decimals_ok(v, n):
    d = [re.search(r"\.(\d+)$", x) for x in " ".join(v[3:]).split() if re.search(r"\d", x)]
    head = re.search(r"\.(\d+)$", v[0])
    return head and len(head.group(1)) == max(2, n) and all((len(m.group(1)) if m else 0) == n for m in d)


def signless(v):
    return not re.search(r"[+\-\u2212]0(\.0*)?(?![\d.:])", " ".join(v))


def each_decimals(r, tag, rows=6):
    out = {}
    for n in (0, 1, 2, 3):
        r.option("edit.results.decimals", n)
        v = card(r, rows)
        out[n] = v
        r.read("%s, %d decimals: every cell follows at once" % (tag, n), "%d in the cells, %d in the big time, no signed zero" % (n, max(2, n)),
               " / ".join(v), lambda _: decimals_ok(v, n) and signless(v))
        r.look("%s, %d decimals" % (tag, n), r.shot("%s-%d" % (tag.replace(" ", "-"), n)), crop=WIDE)
    return out


def screen(r):
    s = six(r)
    s.make(r)
    s.compare_to_best(r)
    for c in range(1, 5):
        r.option("edit.results.col%d" % c, "on")
    s.ride(r, s.FIVE, 1.0)
    s.ride(r, s.FIVE, 0)
    each_decimals(r, "whole run")
    # 2: the load-removed line
    r.option("edit.results.decimals", 2)
    r.option("edit.results.load", "on")
    a = card(r)
    r.shot("load-on")
    r.option("edit.results.load", "off")
    b = card(r)
    r.shot("load-off")
    r.read("Load-removed time ticked, then unticked: its value", "a time, then nothing; the rest the same", "%s | %s" % (a[1], b[1] or "nothing"),
           lambda _: re.search(r"\d", a[1]) and not b[1] and a[0] == b[0] and a[3:] == b[3:])
    r.look("load-removed on, off", "load-on", "load-off", crop=WIDE)
    # 3: the next run after a change
    res = r.g.mod("runresults")
    old = nums(r, e2e.PLUGIN, res + "._resFrom.Times", 6)
    r.option("edit.results.decimals", 3)
    before = card(r)
    s.place(r, s.FIVE)
    s.west(r, 640)
    r.option("edit.results.decimals", 1)
    mid = nums(r, e2e.PLUGIN, res + "._resFrom.Times", 6)
    new = nums(r, e2e.PLUGIN, r.g.mod("runtimer") + ".Times", 6)
    r.read("the old times while the new run's splits came in", "the same, the timer has others", "%s | %s | timer %s" % (old, mid, new),
           lambda _: old == mid and new[0] != old[0])
    s.finish(r, s.FIVE)
    t = nums(r, e2e.PLUGIN, r.g.mod("runtimer") + ".Times", 6)
    v = card(r)
    want = ["%d:%04.1f" % (x // 60, x % 60) for x in t]
    r.read("the new run's finish after the change, SPLIT column", " ".join(want), " / ".join(v), lambda _: decimals_ok(v, 1) and all(
        abs(float(row.split()[0].split(":")[-1]) - x) < 0.101 for row, x in zip(v[3:], t)))
    r.look("the new run's finish, 1 decimal", r.shot("next"), crop=WIDE)


def checkpoint(r):
    """4: the same from a checkpoint."""
    s = six(r)
    s.make(r)
    s.compare_to_best(r)
    for c in range(1, 5):
        r.option("edit.results.col%d" % c, "on")
    r.set("practicerun", "_cpCapture.Value", "true")
    s.place(r, s.FIVE)
    r.g.run("axis Vertical 1 0.4", "wait 0.5", "release all", "wait 3", "axis Vertical 1 0.4", "wait 0.5", "release all", "wait 3")
    run = r.g.mod("practicerun")
    r.until("the state at a checkpoint", lambda: list((e2e.CONFIG / "savestates").rglob(s.FIVE + "*")), 20)
    time.sleep(2)
    r.g.run("call %s %s.RestartFromCheckpoint 1" % (e2e.PLUGIN, run), "wait 1")
    r.until("the restart from the checkpoint", lambda: r.g.get(e2e.PLUGIN, run + "._cpRestoring") == "False", 60)
    r.g.run("wait 1")
    s.finish(r, s.FIVE)
    n = int(r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".SplitRows")) - int(r.g.get(e2e.PLUGIN, r.g.mod("runresults") + "._resFrom.ResumedFrom")) - 1
    r.read("the header", "FROM CHECKPOINT n", r.g.get(e2e.PLUGIN, r.g.mod("runresults") + "._resVs.text"), lambda v: "FROM CHECKPOINT" in v)
    each_decimals(r, "from checkpoint", n)


def level(r):
    """5: splits within 5 ms of the comparison. The comparison's splits are set beside the run's own, mid-run."""
    s = six(r)
    s.make(r)
    s.compare_to_best(r)
    for c in range(1, 5):
        r.option("edit.results.col%d" % c, "on")
    s.ride(r, s.FIVE, 1.0)
    s.ride(r, s.FIVE, 0.5)
    timer = r.g.mod("runtimer")
    s.place(r, s.FIVE)
    s.west(r, 637.6)
    t = nums(r, e2e.PLUGIN, timer + ".Times", 5)[:4]
    seg = [t[0]] + [b - a for a, b in zip(t, t[1:])]
    # row 0 faster by 3 ms, 1 slower by 3 ms, 2 gold (and 3 ms faster), 3 level
    pb = [t[0] + 0.003, t[1] - 0.003, t[2] + 0.003, t[3]]
    best = [seg[0] - 0.1, seg[1] - 0.1, seg[2] + 0.003, seg[3] - 0.1]
    mod = e2e.PLUGIN + " OverlayPlugin._host._modules[bridge]._probe."
    r.g.run("call static:System.Reflection.Assembly LoadFrom C:/Users/user/AppData/Local/Temp/claude/s/277670562708/scratchpad/l1/out/L1.dll",
            "set %s_allTypes null" % mod, "call %s_typeCache.Clear" % mod)
    r.g.run(*["call static:L1 Put PbSplits %d %.7f" % (i, x) for i, x in enumerate(pb)],
            *["call static:L1 Put BestSegments %d %.7f" % (i, x) for i, x in enumerate(best)])
    for n in (0, 3, 2):
        r.option("edit.timer.decimals", n)
        r.look("timer, %d decimals: green, red, gold, uncoloured" % n, r.shot("level-timer%d" % n), crop=s.TIMER)
    r.option("edit.results.decimals", 2)
    s.finish(r, s.FIVE)
    for n in (2, 0, 3):
        r.option("edit.results.decimals", n)
        v = card(r)
        d = [x.split()[1] if len(x.split()) > 1 else "" for x in v[3:7]]
        want = {2: ["0.00"] * 4, 0: ["0"] * 4, 3: None}[n]
        r.read("finish screen, %d decimals: the first four deltas" % n, str(want or "-0.003 +0.003 -0.003 0.000"), " ".join(d),
               lambda _: d == want if want else "003" in d[0] and "003" in d[1] and d[3] == "0.000")
        r.look("finish screen, %d decimals: green, red, gold, uncoloured" % n, r.shot("level-card%d" % n), crop=WIDE)
    print("colours", [r.g.get(e2e.PLUGIN, r.g.mod("runresults") + "._resDeltaColour[%d]" % i) for i in range(4)])


# --- T-2520 -------------------------------------------------------------------------------------------


def amount(r):
    b = r.g.run(*["call %s Inventory.AmountOf %s true" % (LP, i) for i in (SHOES, SUIT)], HELD)
    say = ["".join(re.findall(r"returned (.*)", "\n".join(x.lines))) for x in b]
    return say[:2] + [" ".join(ids(r))]


def dress(r, on):
    g = r.g
    if on:
        for i in (SHOES, SUIT):
            n = "".join(re.findall(r"returned (\d+)", "\n".join(g.run("call %s Inventory.AmountOf %s true" % (LP, i))[0].lines)))
            if n == "0":
                g.run("call %s Inventory.AddItem %s 1 true false null" % (LP, i))
            if i not in ids(r):
                g.run("call %s Inventory.Equip %s false" % (LP, i), "wait 1")
    else:
        for slot in ("Chest", "Feet", "FullBody"):
            g.run("call %s Inventory.UnequipItemAtSlot %s false true false" % (LP, slot), "wait 0.3", errors_ok=True)
    got = ids(r)
    if (SHOES in got) != on or (SUIT in got) != on:
        r.stop("snowshoes and warmsuit %s did not work: worn %s" % ("on" if on else "off", got))


def ids(r):
    b = r.g.run(HELD)[0]
    return re.findall(r"\b\d+\b", " ".join(l for l in b.lines))


def loads(r, sid, what, times, worn, hands):
    """RESTARTs through a Full load: the stall, the log line, the hands and the clothes after."""
    f5, f = five(r), five(r).first(r)
    for i in range(times):
        gap, line, stood = f5.load_wait(r, sid)
        n = "%s, load %d" % (what, i + 1)
        r.read(n + ": load's end to the stop", "about 1.3 s, 1.6 s at the most", gap, lambda v: v <= f5.STOPS)
        r.read(n + ": the hands' line", "worn things %s, no 'Equip refused'" % ("named (worn)" if worn else "not named"), line or "no line",
               lambda v: "refused" not in v and ("(worn)" in v) == worn and (not worn or v.count("(worn)") == 2))
        a = amount(r)
        h = [f5.value(x) for x in r.g.run(f5.HAND, f5.LIGHTER_HELD)]
        r.read(n + ": snowshoes, warmsuit owned; held ids; right, left hand", "hands %s" % hands, "%s | %s" % (a, h),
               lambda v: [x if x in (f5.AXE, f5.LIGHTER) else "-" for x in map(str, h)] == hands and
               ((SHOES in re.findall(r"\d+", a[2])) == worn) and ((SUIT in re.findall(r"\d+", a[2])) == worn) and (not worn or a[:2] == ["1", "1"]))
        if i == 0:
            r.look(n + ": in the wait", r.shot("w-" + sid), crop=f5.MIDDLE)
    if f.holding(r.g):
        f.move(r.g)


KINDS = (("lit", "lighter and axe", dict(lighter=True), ["80", "48"]), ("axe", "only the axe", {}, ["80", "-"]),
         ("empty", "empty hands", dict(axe=False), ["-", "-"]))


def stall(r, worn, times):
    f5 = five(r)
    r.cheats(GodMode=True, NoEnemies=False)
    y = f5.on_place(r)
    here = (f5.first(r).X, y, f5.first(r).Z)
    for tag, what, kw, hands in KINDS:
        dress(r, worn)
        sid = "e2e-b-%s-%s" % ("worn" if worn else "bare", tag)
        f5.make_state(r, sid, here, hands=True, load=True, **kw)
        if (SHOES in ids(r)) != worn:
            r.stop("the clothes changed before the capture: %s" % ids(r))
        loads(r, sid, "%s, %s" % ("both worn" if worn else "nothing worn", what), times, worn, hands)


def worn_loads(r):
    stall(r, True, 2)


def bare_loads(r):
    stall(r, False, 3)


def crossed(r):
    """4 and 5: the states of the two steps before, restarted with the clothes the other way round; a blueprint out."""
    f5 = five(r)
    r.cheats(GodMode=True, NoEnemies=False)
    y = f5.on_place(r)
    here = (f5.first(r).X, y, f5.first(r).Z)
    # the spots' file holds the last one only: each state is made here again
    dress(r, True)
    f5.make_state(r, "e2e-b-on", here, hands=True, load=True)
    dress(r, False)
    loads(r, "e2e-b-on", "captured with both on, restarted with neither", 1, True, ["80", "-"])
    dress(r, False)
    f5.make_state(r, "e2e-b-off", here, hands=True, load=True)
    dress(r, True)
    loads(r, "e2e-b-off", "captured with neither, restarted with both on", 1, False, ["80", "-"])
    dress(r, True)
    pr = "call static:ForestOverlay.Game.BuildProbe "
    f5.make_state(r, "e2e-b-plan", here, hands=True, load=True, prepare=lambda r: [pr + "Make Fire", "wait 1.2"])
    r.shot("plan-capture")
    r.g.run(pr + "Away", "wait 1", errors_ok=True)
    mark = r.mark()
    gap, line, stood = f5.load_wait(r, "e2e-b-plan")
    said = [l.split("] ", 1)[-1][:200] for l in r.said(mark).splitlines() if re.search("blueprint|pulled out", l)]
    r.read("a blueprint out, both worn: load's end to the stop", "1.6 s at the most", gap, lambda v: v <= f5.STOPS)
    r.read("a blueprint out: it comes back", "pulled out", " ; ".join(said) or "no line", lambda v: "pulled out" in v)
    r.read("a blueprint out: the hands' line; owned, held", "no 'Equip refused', both worn, one each", "%s | %s" % (line, amount(r)),
           lambda v: "refused" not in v and SHOES in ids(r) and SUIT in ids(r))
    r.look("the blueprint at the capture, after the load", "plan-capture", r.shot("plan-after"))


STEPS = [
    ("5s", "finish screen: decimals, load line, the next run", ["T-2521"], screen, False),
    ("5c", "from a checkpoint", ["T-2521"], checkpoint, False),
    ("5l", "within 5 ms of the comparison", ["T-2521"], level, False),
    ("6w", "Full loads, both worn", ["T-2520"], worn_loads, False),
    ("6b", "Full loads, nothing worn", ["T-2520"], bare_loads, False),
    ("6x", "worn the other way round, a blueprint", ["T-2520"], crossed, False),
]
