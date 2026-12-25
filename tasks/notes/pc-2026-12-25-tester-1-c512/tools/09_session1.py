"""T-2112 session 1: T-2541, T-2520, T-2540 in one start of the game."""
import json
import re
import time

import e2e

NAME, FILES = "v0.24.512 session 1", "both"
LP = "static:TheForest.Utils.LocalPlayer"
NOW, PACE = "get static:UnityEngine.Time realtimeSinceStartup", "get static:UnityEngine.Time timeScale"
LIGHT = "get %s Inventory.DefaultLight." % LP
STEP = "static:ForestOverlay.Game.LoadStep"
OUT = {"loads": [], "gc": {}}
STICK = "57"


def keep(r, **kw):
    OUT.update(kw)
    (r.folder / "session1.json").write_text(json.dumps(OUT, indent=1))


def paths(r):
    """Which spelling the bridge takes for the lighter's two fields (the player is a new one after each load, a path isn't)."""
    if "sparks" in OUT:
        return OUT["sparks"], OUT["flame"]
    tried = [LIGHT + "_sparks"] + [LIGHT + "_lighterFlame" + p for p in (".activeSelf", ".GameObject.activeSelf")]
    b = r.g.run(*tried, errors_ok=True)
    good = [x.cmd for x in b[1:] if not x.error and re.search("True|False", " ".join(x.lines))]
    if b[0].error or not good:
        r.stop("the lighter's fields could not be read: %s" % [(x.cmd, x.error, x.lines) for x in b])
    OUT["sparks"], OUT["flame"] = tried[0], good[0]
    return tried[0], good[0]


def heap(r):
    b = r.g.run("call static:System.GC GetTotalMemory true", "call static:System.GC GetTotalMemory true")
    return [round(int(re.search(r"returned (\d+)", "\n".join(x.lines)).group(1)) / 2**20) for x in b]


def counts(r):
    return [int(r.g.get(STEP, n + ".Count")) for n in ("Running", "Over")]


def changes(rows):
    out = []
    for t, s, f in rows:
        if not out or out[-1][1:] != [s, f]:
            out.append([t, s, f])
    return out


def one(r, i, sid, lighter):
    """One RESTART through a Full load: its row."""
    f5, b7 = r.shared("05_clock_start"), r.shared("07_start_b")
    f, mark = f5.first(r), r.mark()
    ask = [NOW, PACE] + (list(paths(r)) if lighter else []) + ["wait 0.01"]
    k = len(ask)
    b = r.g.run(NOW, "restart " + sid, *ask * (56 if lighter else 90), timeout=300)
    t0, b = f.number(b[0]), b[2:]
    at = [f.number(x) for x in b[::k]]
    pace = [f.number(x) for x in b[1::k]]
    still = [t for t, p in zip(at, pace) if p == 0]
    said = r.said(mark)
    m = re.search(f5.ARMS, said)
    h = re.findall(r"Load (\d+) finished: Mono heap (\d+) MB", said)
    row = dict(load=i, seconds=round(at[0] - t0, 2), stop=round(still[0] - at[0], 3) if still else None,
               sampled=round(at[-1] - at[0], 1), step=round(max(y - x for x, y in zip(at, at[1:])), 2),
               heap=[int(x[1]) for x in h], line=m.group(1).strip() if m else None, hands=[f5.value(x) for x in r.g.run(f5.HAND, f5.LIGHTER_HELD)],
               worn=b7.amount(r))
    if lighter:
        rows = [(round(t - at[0], 2), f5.value(s), f5.value(x)) for t, s, x in zip(at, b[2::k], b[3::k])]
        row["flame"] = changes(rows)
    else:
        row["blueprint"] = [l.split("] ", 1)[-1][:160] for l in said.splitlines() if re.search("blueprint|pulled out", l)]
    row["log"] = [l[:260] for l in said.splitlines() if re.search(r"Load timing|Load \d+ finished|held at capture|the world waits|xception", l)]
    OUT["loads"].append(row)
    keep(r)
    r.say(json.dumps({a: v for a, v in row.items() if a != "log"}))
    return row


def first_strike(row):
    """10 with the Equip, then straight to 0 with the flame on, about 0.5 s later: (ok, seconds)."""
    c = row["flame"]
    for i, (t, s, x) in enumerate(c):
        if s == "10" and i + 1 < len(c):
            n = c[i + 1]
            return n[1] == "0" and n[2] == "True" and n[0] - t <= 0.85, round(n[0] - t, 2)
    return False, None


def worn_ok(row):
    ids = re.findall(r"\d+", row["worn"][2])
    return "199" in ids and "299" in ids and row["worn"][:2] == ["1", "1"]


def line_ok(row):
    return row["line"] and "refused" not in row["line"] and row["line"].count("(worn)") == 2


def ready(r):
    f5, b7 = r.shared("05_clock_start"), r.shared("07_start_b")
    r.cheats(GodMode=True, NoEnemies=False)
    y = f5.on_place(r)
    b7.dress(r, True)
    return f5, b7, (f5.first(r).X, y, f5.first(r).Z)


def lit(r):
    f5, b7, here = ready(r)
    f5.make_state(r, "e2e-9-lit", here, hands=True, lighter=True, load=True)
    paths(r)
    keep(r, slot=r.g.run("call static:TheForest.Utils.SaveSlotUtils GetLocalSlotPath")[0].lines[-1][-60:])
    for i in range(1, 9):
        row = one(r, i, "e2e-9-lit", True)
        n = "load %d, lighter and axe: " % i
        ok = first_strike(row)
        r.read(n + "first strike lights it", "10, then 0 with the flame, about 0.5 s later", [ok[1], row["flame"]], lambda v: ok[0])
        r.read(n + "load's end to the stop", "2.1 s at the most", row["stop"], lambda v: v <= 2.1)
        r.read(n + "worn, line, hands", "both worn, (worn) twice, none refused, 80 and 48", [row["line"], row["worn"], row["hands"]],
               lambda v: line_ok(row) and worn_ok(row) and row["hands"] == ["80", "48"])
        if i in (1, 5):
            r.look(n + "the wait: flame, axe, clothes", r.shot("lit%d" % i))
        if i == 2:
            OUT["gc"]["after 2"] = heap(r)
            keep(r)
            r.say("memory after load 2: %s" % OUT["gc"]["after 2"])


def plan(r):
    f5, b7, here = ready(r)
    pr = "call static:ForestOverlay.Game.BuildProbe "
    f5.make_state(r, "e2e-9-plan", here, hands=True, load=True, prepare=lambda r: [pr + "Make Fire", "wait 1.2"])
    r.shot("plan-capture")
    r.g.run(pr + "Away", "wait 1", errors_ok=True)
    for i in range(9, 14):
        row = one(r, i, "e2e-9-plan", False)
        n = "load %d, blueprint out: " % i
        r.read(n + "load's end to the stop", "1.6 s at the most", row["stop"], lambda v: v <= 1.6)
        r.read(n + "it is back, both worn, none refused", "pulled out, 1 and 1, 199 and 299", [row["blueprint"], row["line"], row["worn"]],
               lambda v: "pulled out" in " ".join(v[0]) and line_ok(row) and worn_ok(row))
        if i in (9, 13):
            r.look(n + "the wait", "plan-capture", r.shot("plan%d" % i))
    # `one` read on for about 5 s after the load's end
    c = counts(r)
    OUT["gc"]["after 13"] = heap(r)
    keep(r, counts_after_13=c)
    r.read("Running, Over 5 s after load 13", "0, 0", c, lambda v: v == [0, 0])
    if f5.first(r).holding(r.g):
        f5.first(r).move(r.g)
        time.sleep(2)
        r.say("the same after the first move: %s" % counts(r))
    a, z = OUT["gc"]["after 2"], OUT["gc"]["after 13"]
    r.read("memory, second read after load 2 and after load 13", "within 60 MB", [a, z], lambda v: v[1][1] - v[0][1] <= 60)
    L = {x["load"]: x for x in OUT["loads"]}
    r.read("command to load's end, load 3 and load 13", "within 1 s", [L[3]["seconds"], L[13]["seconds"]], lambda v: abs(v[1] - v[0]) <= 1)
    r.read("heap lines, loads 1 to 13", "below about 700, no steady climb", [L[i]["heap"] for i in range(1, 14)],
           lambda v: all(x and x[0] < 700 for x in v))


def away(r):
    """The blueprint gone and the hands empty, waited for: what the last step held kept the axe out."""
    f = r.shared("05_clock_start").first(r)
    if f.holding(r.g):
        f.move(r.g)
    r.g.run("call static:ForestOverlay.Game.BuildProbe Away", "wait 1", "call %s Inventory.StashLeftHand" % LP,
            "call %s Inventory.StashEquipedWeapon false" % LP, "wait 3", errors_ok=True)


def plan_fresh(r):
    f5, b7, here = ready(r)
    pr = "call static:ForestOverlay.Game.BuildProbe "
    f5.make_state(r, "e2e-9-plan", here, hands=True, load=True, prepare=lambda r: [pr + "Make Fire", "wait 1.2"])
    r.g.run(pr + "Away", "wait 1", errors_ok=True)
    for i in range(1, 6):
        row = one(r, i, "e2e-9-plan", False)
        r.read("fresh start, load %d, blueprint out: load's end to the stop" % i, "1.6 s at the most", row["stop"], lambda v: v <= 1.6)
        r.read("fresh start, load %d: it is back, both worn, none refused" % i, "pulled out", [row["blueprint"], row["line"], row["worn"]],
               lambda v: "pulled out" in " ".join(v[0]) and line_ok(row) and worn_ok(row))
        if i == 2:
            OUT["gc"]["after 2"] = heap(r)


def fast(r):
    away(r)
    f5, b7, here = ready(r)
    f, g = f5.first(r), r.g
    f5.make_state(r, "e2e-9-fast", here, hands=True, load=True)
    n = "get %s Running.Count" % STEP
    b = g.run("restart e2e-9-fast", *[NOW, n, "restart e2e-9-fast"] * 3, NOW, n, "wait 5", n, "get %s Over.Count" % STEP, timeout=400)
    run = [f5.value(x) for x in b if x.cmd == n]
    r.read("Full load restarted at once after the last one's end, 3 times: Running after each load, 5 s later", "1 at the most", run,
           lambda v: len(v) == 5 and all(int(x) <= 1 for x in v))
    gc = heap(r)
    if f.holding(g):
        f.move(g)
        time.sleep(2)
    c = counts(r)
    r.read("then, played on for 2 s: Running, Over", "0, 0", c, lambda v: v == [0, 0])
    r.read("memory after them against after load 2", "within 60 MB", [OUT["gc"].get("after 2"), gc], lambda v: v[1][1] - v[0][1] <= 60)
    keep(r, fast_running=run, fast_counts=c, fast_gc=gc)


def quick(r):
    f5, b7, here = ready(r)
    f, g = f5.first(r), r.g
    take = ["call %s Inventory.AddItem %s 2 true false null" % (LP, STICK), "wait 0.5", "call %s Inventory.Equip %s false" % (LP, STICK), "wait 2"]
    f5.make_state(r, "e2e-9-stick", here, hands=True, axe=False, prepare=lambda r: take)
    much, view = "call %s Inventory.AmountOf %s true" % (LP, STICK), "get %s Inventory.RightHand._held.GameObject.activeInHierarchy" % LP
    say = lambda x: "".join(re.findall(r"returned (.*)", "\n".join(x.lines)))
    b = g.run(f5.HAND, much, view, errors_ok=True)
    was = [f5.value(b[0]), say(b[1]), f5.value(b[2])]
    if was[0] != STICK:
        r.stop("no stick in the hand at the capture: %s" % was)
    r.shot("stick-capture")
    for turn in (1, 2):
        mark = r.mark()
        ask = [NOW, f5.HAND, view, "wait 0.03"]
        b = g.run(NOW, "restart e2e-9-stick", NOW, "restart e2e-9-stick", *ask * 25, "axis Vertical 1 0.5", *ask * 45, much, timeout=200, errors_ok=True)
        rows = [x for x in b[4:-1] if not x.cmd.startswith("axis")]
        at = [f.number(x) for x in rows[::4]]
        seen = changes([(round(t - at[0], 2), f5.value(h), f5.value(v)) for t, h, v in zip(at, rows[1::4], rows[2::4])])
        times = [round(f.number(b[2]) - f.number(b[0]), 2), round(at[0] - f.number(b[2]), 2)]
        r.read("two Quick loads at once, stick out, turn %d: hand and its model from the second's end, %.1f s" % (turn, at[-1] - at[0]),
               "%s in view all the time, %s of them" % (STICK, was[1]), [seen, say(b[-1]), "restarts took %s s" % times],
               lambda v: all(h == STICK and w == "True" for _, h, w in v[0]) and v[1] == was[1])
        r.say("\n".join(l[:240] for l in r.said(mark).splitlines() if re.search(r"hand|held|LoadStep", l, re.I)))
        r.look("turn %d: the stick as at the capture" % turn, "stick-capture", r.shot("stick%d" % turn))


def watch(r, seconds, done):
    """(time, _sparks, flame) read about every 0.1 s until done(changes) or the time is up."""
    f5 = r.shared("05_clock_start")
    f, rows = f5.first(r), []
    end = time.time() + seconds
    while time.time() < end and not done(changes(rows)):
        b = r.g.run(*[NOW, *paths(r), "wait 0.05"] * 25)
        rows += [(round(f.number(b[i]), 2), f5.value(b[i + 1]), f5.value(b[i + 2])) for i in range(0, len(b), 4)]
    t = rows[0][0]
    return [[round(a - t, 2), s, x] for a, s, x in changes(rows)]


def goes_on(r):
    away(r)
    f5, b7, here = ready(r)
    f, g = f5.first(r), r.g
    f5.make_state(r, "e2e-9-lit", here, hands=True, lighter=True, load=True)
    g.run("restart e2e-9-lit", "wait 3", timeout=300)
    f.move(g)
    on = lambda c: sum(1 for p, q in zip(c, c[1:]) if p[2] == "False" and q[2] == "True")
    c = watch(r, 100, lambda c: on(c) >= 3)
    keep(r, goes_on=c)
    r.read("played on: it goes out and lights again by itself", "out and on again", [on(c), c], lambda v: v[0] >= 1)
    f5.make_state(r, "e2e-9-axe", here, hands=True, load=True)
    all_ = []
    for load in range(3):
        g.run("restart e2e-9-axe", "wait 2.5", timeout=300)
        f.move(g)
        for take in range(3):
            g.run("press Lighter 5")
            c = watch(r, 12, lambda c: any(x[2] == "True" for x in c))
            strikes = [int(x[1]) for x in c if x[2] == "False"]
            all_.append(dict(load=load + 1, take=take + 1, failed=max(strikes or [0]), lit=any(x[2] == "True" for x in c), seen=c))
            if load == 0 and take == 0:
                r.look("the lighter taken out after a load with the axe only", r.shot("taken"))
            g.run("call %s Inventory.StashLeftHand" % LP, "wait 2.5", errors_ok=True)
    keep(r, taken=all_)
    r.read("axe only, the lighter taken out 9 times: strikes that failed before the flame", "not 0 every time", [x["failed"] for x in all_],
           lambda v: any(v) and all(x["lit"] for x in all_))


def practice(r):
    g = r.g
    p = "%s %s" % (e2e.PLUGIN, g.mod("practice"))
    g.run("tab practice", "wait 0.5")
    for page in ("Local", "Online"):
        g.run("set %s._page %s" % (p, page), "wait 1")
        r.look("the Practice list, " + page, r.shot("practice-" + page.lower()))


STEPS = [
    ("2r", "a blueprint out, first loads of a fresh start", ["T-2520"], plan_fresh, False),
    ("1", "8 Full loads, lighter lit", ["T-2541", "T-2520"], lit, False),
    ("2", "5 Full loads, a blueprint out; memory", ["T-2520", "T-2540"], plan, False),
    ("4a", "Full loads at once after each other", ["T-2540"], fast, False),
    ("4b", "Quick loads at once after each other", ["T-2540"], quick, False),
    ("5", "the lighter after it", ["T-2541"], goes_on, False),
    ("6", "the Practice list", ["T-2542"], practice, False),
]
