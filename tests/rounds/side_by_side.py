"""A run filmed at given moments, then its replay stood at the same moments (r.shared("side_by_side")), for the replay
rounds 27 to 40. A picture holds the game up for about a second, so the run's own clock is read just before each one and
the replay is put to that time. What is known of the run is kept as <spot>.json in the round's folder."""
import json
import re
import time

import e2e

ME = "static:TheForest.Utils.LocalPlayer"
ATMOSPHERE = "static:TheForestAtmosphere"
SPIKES = "call static:ForestOverlay.Game.FrameTimer Spikes"
SPIKED = r"(?:returned \"?|Spikes: )(\d+) frame"

# The game's item ids the rounds use: id, a part of the game's own name for it (named() proves them once a play).
AXE, STICK, ROCK, ROPE, CLOTH, BOOZE, SAP, FEATHER = 80, 57, 53, 54, 33, 37, 104, 42
MEAT, SPEAR, ARROW, FLARE, MOLOTOV, BOMB, LIGHTER, FLASHLIGHT, MAP = 123, 56, 83, 43, 71, 29, 48, 51, 169
NAMES = {AXE: "axe", STICK: "stick", ROCK: "rock", ROPE: "rope", CLOTH: "cloth", BOOZE: "booze", SAP: "sap", FEATHER: "feather", MEAT: "meat",
         SPEAR: "spear", ARROW: "arrow", FLARE: "flare", MOLOTOV: "molotov", BOMB: "bomb", LIGHTER: "lighter", FLASHLIGHT: "flash", MAP: "map"}


def lib(r):
    return r.shared("replays")


def runner(r):
    return "%s %s" % (e2e.PLUGIN, r.g.mod(lib(r).RUN))


def elapsed(r):
    return "get %s %s.Run.Recorder.Elapsed" % (e2e.PLUGIN, r.g.mod("runtimer"))


def value(block):
    return e2e.parse_value(block.lines[0]) if block.lines and not block.error else None


def number(block):
    m = re.match(r"-?[\d.]+", value(block) or "")
    return float(m.group(0)) if m else None


# --- items -------------------------------------------------------------------------------------------


def named(r, *ids):
    """Stops the step when an id is not the item the round means."""
    for i in ids:
        b = r.g.run("call %s.Ctx.Inventory.NameForId %d" % (runner(r), i))[0]
        name = b.lines[0].replace("returned", "").strip().strip('"') if b.lines else ""
        if NAMES[i] not in name.lower():
            r.stop("item %d is '%s' in this game, not a %s" % (i, name, NAMES[i]))


def add(item, n=1):
    return "call %s Inventory.AddItem %d %d true false null" % (ME, item, n)


def equip(item):
    return "call %s Inventory.Equip %d false" % (ME, item)


STASH = ("call %s Inventory.StashLeftHand" % ME, "call %s Inventory.StashEquipedWeapon false" % ME, "wait 1.5")


def many(r, item):
    m = re.search(r"(-?\d+)\s*$", "\n".join(r.g.run("call %s Inventory.AmountOf %d false" % (ME, item))[0].lines))
    return int(m.group(1)) if m else None


def held(r, item, seconds=6):
    """The item to the right hand, seen there."""
    r.g.run(add(item), equip(item))
    r.until("item %d in the hand" % item, lambda: r.g.get(ME, "Inventory.RightHand._itemId") == str(item), seconds)


# --- the run -----------------------------------------------------------------------------------------


def note(r, sid):
    return r.folder / (sid + ".json")


def known(r, sid):
    return json.loads(note(r, sid).read_text(encoding="utf-8")) if note(r, sid).exists() else None


def moment(r, film, name, more=()):
    """The run's clock, the camera, and a picture of this very moment."""
    f = lib(r).first(r)
    b = r.shot_after("run-" + name, *["get " + p for p in more], elapsed(r), f.CAMERA, elapsed(r))
    before, t = number(b[-3]), number(b[-1])
    if before is None or t is None:
        r.stop("the run's clock could not be read at " + name)
    # one line a frame: the camera stood there between the two reads, the picture comes after the second
    film["at"][name] = {"t": t, "seen": (before + t) / 2, "camera": f.vec(b[-2]), "more": [value(x) for x in b[:-3]]}


def trace(r, film, name, lines, times=8, gap=0.12):
    """`lines` (keys held), then the camera read `times` times with the run's clock before and after each."""
    f = lib(r).first(r)
    one = [elapsed(r), f.CAMERA, elapsed(r), "wait %.2f" % gap]
    b = r.g.run(*lines, *(one * times), "release all", timeout=60)[len(lines):]
    out = []
    for i in range(times):
        a, z = number(b[4 * i]), number(b[4 * i + 2])
        if a is None or z is None:
            r.stop("the run's clock could not be read in " + name)
        out.append(((a + z) / 2, f.vec(b[4 * i + 1])))
    film["traces"][name] = out


def film(r, sid, acts, state=None, day=30, more=(), at=None, armed=None, walk=None):
    """A run of its own spot, made once a play. `acts`: (seconds of the run, what to do, the moment's name or None); what
    to do = bridge lines, or a function of (r, film). `state`: make_state's own words, None for a spot with no start
    state; `day`: the time of day it starts at; `more`: values read at each moment; `at`: where, else the rounds' flat place;
    `armed(r, film)`: done in the wait for the first move; `walk(r, film)`: he walks into the end instead of being put there,
    and this is done just before (out["walked"]: whether he came there on foot)."""
    x, g = lib(r), r.g
    f = x.first(r)
    if known(r, sid) and x.files(r).runs(sid) and x.files(r).in_list(r, sid):
        return known(r, sid)
    y = x.calm(r)
    r.undo("set %s Instance.TimeOfDay %s" % (ATMOSPHERE, g.get(ATMOSPHERE, "Instance.TimeOfDay") or day))
    g.run("set %s Instance.TimeOfDay %s" % (ATMOSPHERE, day), "wait 0.5")
    place = at or (f.X, y, f.Z)
    if not x.files(r).in_list(r, sid):
        if state is None:
            e2e.segments(r.context(), x.clock(r).ends(f.spot(sid, place[0], place[1] + 0.1, place[2])))
        else:
            x.clock(r).make_state(r, sid, place, narrow=True, **state)
    mark, out = r.mark(), {"at": {}, "traces": {}, "place": place}
    had = len(x.files(r).runs(sid))
    g.run("release all", "tab close", "select " + sid, "restart " + sid, timeout=300)
    r.until("the wait for the first move at " + sid, lambda: f.holding(g), 60)
    if armed:
        armed(r, out)
    g.run("wait 0.5", "axis Vertical 1 0.3", "wait 0.5")
    if f.holding(g):
        r.stop("the first steps did not start the clock of " + sid)
    for when, do, name in acts:
        now = number(g.run(elapsed(r))[0])
        if now is not None and when > now:
            g.run("wait %.2f" % (when - now), timeout=when - now + 60)
        if callable(do):
            do(r, out)
        elif do:
            g.run(*do, timeout=120)
        if name:
            moment(r, out, name, more)
    if walk:
        g.run("release all", "wait 0.5", "tp %.2f %.2f %.2f 270" % (f.END + 5, f.Y, f.Z), "wait 1.5")
        walk(r, out)
        g.run("axis Vertical 1 2.5", "wait 3")
        out["walked"] = bool(f.card(g))
    if not out.get("walked"):
        g.run("release all", "wait 0.5", "tp %.2f %.2f %.2f 270" % (f.END, f.Y, f.Z), "wait 0.3")
    r.until("the finish of " + sid, lambda: f.card(g), 15)
    r.until("the run of %s on disk" % sid, lambda: len(x.files(r).runs(sid)) > had, 20)
    g.run("call %s %s.CloseResults" % (e2e.PLUGIN, g.mod("runresults")), "tab close")
    out["said"] = [l for l in r.said(mark).splitlines() if "the run recorded" in l or ("[Warning" in l and "Replay" in l)]
    note(r, sid).write_text(json.dumps(out), encoding="utf-8")
    return out


def recorded(out, about):
    """The numbers of the log's `Replay <about>: the run recorded ...` line; [] when it was not said."""
    line = [l for l in out["said"] if "Replay %s: the run recorded" % about in l]
    return [int(n) for n in re.findall(r"\b\d+\b", line[-1].split("the run recorded")[1])] if line else []


def holds(r, out, about, words, fewest):
    """The run's own record, by the log: `fewest` = the least each number may be."""
    r.read("the run's record: " + words, "at least " + ", ".join(map(str, fewest)), recorded(out, about),
           lambda v: len(v) >= len(fewest) and all(a >= b for a, b in zip(v, fewest)))


# --- the replay --------------------------------------------------------------------------------------


def show(r, sid):
    """WATCH, paused at its start; gives back the log's mark from before it."""
    x = lib(r)
    mark = r.mark()
    x.watch(r, sid)
    r.g.run("wait 0.5")
    hold(r)
    return mark


def hold(r):
    """The replay that is on, paused."""
    x = lib(r)
    if x.get(r, "_clock.Paused") != "True":
        r.g.run("call %s._clock.TogglePause" % runner(r), "wait 0.3")
    if x.get(r, "_clock.Paused") != "True":
        r.stop("the replay would not pause")


def view(r, name):
    """FirstPerson, ThirdPerson or Free."""
    if name == "ThirdPerson" and lib(r).get(r, "_camView") != name:
        r.g.run("call %s._orbit.Wheel -2" % runner(r))
    r.g.run("call %s.SetView %s" % (runner(r), name), "wait 0.6")
    got = lib(r).get(r, "_camView")
    if got != name:
        r.stop("the view is %s, not %s" % (got, name))


def stand(r, t):
    """The bridge lines that put the paused replay to a time of the run."""
    return ("set %s._clock.T %.4f" % (runner(r), t), "set %s._camSnap true" % runner(r), "wait 0.5")


def camera(r):
    return "get %s._replayCam.Camera.transform.position" % runner(r)


def off(r, spots):
    """How far the replay's camera is from the run's, in metres, at each (time, place)."""
    f = lib(r).first(r)
    out = []
    for t, place in spots:
        b = r.g.run(*stand(r, t), camera(r))[-1]
        out.append(round(e2e.dist(f.vec(b), place), 3))
    return out


def faded(r, most=15):
    """A paused replay that has just jumped into a cave: until the light has faded to the cave's (T-2268)."""
    end = time.time() + most
    while time.time() < end:
        left = number(r.g.run("get static:ForestOverlay.Game.WorldPace _fadeLeft")[0])
        if left is None or left <= 0:
            break
        time.sleep(0.5)
    r.g.run("wait 0.5")


def beside(r, out, names, what, sight="FirstPerson", crop=None, tag="replay"):
    """The replay at each named moment, its picture beside the run's, for the eye."""
    view(r, sight)
    shots = []
    for name in names:
        if name not in out["at"]:
            r.stop("the run has no moment " + name)
        r.g.run(*stand(r, out["at"][name]["t"]))
        faded(r)
        shots += ["run-" + name, r.shot("%s-%s" % (tag, name))]
    r.look("%s (each pair: the run, then the replay in %s)" % (what, {"FirstPerson": "first person", "ThirdPerson": "third person", "Free": "FREE CAM"}[sight]),
           *shots, crop=crop)


def eyes(r, out, limit=0.08):
    """First person, standing at every filmed moment: the camera where the run's was."""
    view(r, "FirstPerson")
    names = sorted(out["at"], key=lambda n: out["at"][n]["t"])
    far = off(r, [(out["at"][n]["seen"], out["at"][n]["camera"]) for n in names])
    r.read("the replay's camera from the run's at %s, metres" % ", ".join(names), "%.2f at the most" % limit, far, lambda v: v != [] and max(v) <= limit)


def warned(r, mark, known=None):
    """The overlay's own warnings since the mark. `known`: (a pattern, the id it is filed under) of one that is no news here:
    it is printed and named, not judged."""
    said = r.said(mark)
    own = [l.split("]", 1)[-1].strip()[:140] for l in said.splitlines() if "[Warning" in l and ("Replay" in l or "Arms replica" in l or "Held things" in l or "Weapon upgrades" in l)]
    old = [l for l in own if known and re.search(known[0], l)]
    own = [l for l in own if l not in old]
    for l in old:
        print("known, %s: %s" % (known[1], l))
    r.read("warnings of the replay in the log" + (", but for %d of %s" % (len(old), known[1]) if old else ""), "a start line and no warning", ["on" if "Replay camera: on" in said else "no start line"] + own[:3], lambda v: v == ["on"])


def over(r, mark, known=None):
    """Out of the replay; what the log warned of."""
    lib(r).leave(r)
    warned(r, mark, known)


def stutter(text):
    """The longest frame a Spikes answer tells of, ms; None when it says nothing or does not name every frame it counts."""
    m = re.search(SPIKED, text)
    named = [float(n) for n in re.findall(r"([\d.]+) ms \(frame", text)]
    if not m or len(named) < int(m.group(1)):
        return None
    return max(named or [0.0])


def longest(r):
    """The longest frame since the last Spikes, ms. The bridge cuts a long reply short: then the log's own line is read."""
    mark = r.log.mark()
    reply = "\n".join(r.g.run(SPIKES)[0].lines)
    took, m = stutter(reply), re.search(SPIKED, reply)
    if took is None and m:
        whole = [l for l in re.findall(r"Spikes: [^\r\n]*", r.said(mark)) if re.search(SPIKED, l) and re.search(SPIKED, l).group(1) == m.group(1)]
        took = stutter(whole[-1]) if whole else None
    return took


# --- things made for a run ----------------------------------------------------------------------------


def raised(r, kind, at):
    """A finished building of the game's own prefab standing at `at`; gone when the step ends. Its handle."""
    handle = r.shared("10_enemies_deaths").raise_building(r, kind)
    r.undo("destroy " + handle)
    r.g.run("set %s Transform.position %.2f,%.2f,%.2f" % ((handle,) + tuple(at)), "wait 1")
    return handle


def tilt(pitch):
    """The view `pitch` degrees down, as docs/game-notes.md writes it: the bridge's tp turns the body alone."""
    return ("set %s CamRotator.targetAngles %d,0,0" % (ME, -pitch), "set %s CamRotator.followAngles %d,0,0" % (ME, -pitch), "set %s CamRotator.fixCameraRotation true" % ME)


def go_to(at, yaw=270, pitch=0):
    return ("tp %.2f %.2f %.2f %d" % (at[0], at[1] + 0.1, at[2], yaw),) + tilt(pitch)


# --- what stands round him -----------------------------------------------------------------------------


PLACE = re.compile(r"\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)")


def nearest(r, kind, metres, word="", most=200):
    """[(handle, place)] of the active objects with that component whose line holds `word`, the nearest first."""
    found = []
    for l in r.g.run("type %s %g max=%d" % (kind, metres, most), errors_ok=True)[0].lines:
        h, at = re.match(r"\s*(#-?\d+)", l), PLACE.search(l)
        if h and at and word.lower() in l.lower():
            found.append((h.group(1), tuple(float(v) for v in at.groups())))
    return found


def before_it(at, back=2.5, pitch=20):
    """East of a thing, `back` metres off, looking at it."""
    return ("tp %.2f %.2f %.2f 270" % (at[0] + back, at[1] + 1, at[2]),) + tilt(pitch)


def played(r, t, lead=1.5):
    """The replay played for `lead` seconds up to a time of the run, then paused there: for what needs the world to move."""
    g = r.g
    g.run(*stand(r, max(0.0, t - lead)))
    toggle = "call %s._clock.TogglePause" % runner(r)
    g.run(toggle, "wait %.2f" % min(lead, t), toggle, "wait 0.3")
    if lib(r).get(r, "_clock.Paused") != "True":
        r.stop("the replay would not pause")
