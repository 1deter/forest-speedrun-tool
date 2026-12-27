"""Round 18 of the test plan (final-test-plan.md): the Views tab's pages and what they switch on. WORLD's page itself is
beside its mock in round 53. Played by scripts/play-round.py."""
import re
import threading

import e2e

NAME = "Views"
FILES = "both"
SPOT = "e2e-r18-run"
WORLD, LINES, REPLAY = 0, 1, 2
VIEWS = "debugview"
DAY = "static:TheForestAtmosphere Instance.TimeOfDay"
BOXES = "static:ForestOverlay.Game.CaveBlockers"
SLAB = 10   # of 255, over the whole picture: a black slab gone from it changed 58 to 85, a still scene under 0.5 (tasks/notes/pc-2026-12-22f)


def lib(r):
    return r.shared("replays")


def path(r, field, module=VIEWS):
    return "%s %s.%s" % (e2e.PLUGIN, r.g.mod(module), field)


def get(r, field, module=VIEWS):
    return lib(r).get(r, field, module).strip('"')


def answer(r, line, *more):
    """What a call of the overlay gives back, None when it says nothing."""
    m = re.search(r"returned (.*)", "\n".join(r.g.run("call " + line, *more)[0].lines))
    return m.group(1).strip().strip('"') if m else None


def number(text):
    m = re.match(r"-?[\d.]+", text or "")
    return float(m.group(0)) if m else float("nan")


def page(r, n):
    r.shared("pages").typed(r, "open views")
    r.g.run("set %s %d" % (path(r, "_page"), n), "wait 0.6")


def closed(r):
    r.g.run("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.6")


def grey(r, name):
    """How light the picture's middle is, 0 to 255."""
    try:
        from PIL import Image
    except ImportError:
        return r.stop("Pillow is not installed: no picture can be measured")
    try:
        im = Image.open(r.folder / (name + ".png")).convert("L")
    except OSError as e:
        return r.stop("the picture %s can't be read: %s" % (name, e))
    w, h = im.size
    small = im.crop((w // 5, h // 4, w * 4 // 5, h * 3 // 4)).resize((1, 1), Image.BOX)
    return small.getpixel((0, 0))


def changed(r, one, two):
    """The mean difference of two pictures' pixels, 0 to 255."""
    try:
        from PIL import Image, ImageChops, ImageStat
    except ImportError:
        return r.stop("Pillow is not installed: no picture can be measured") or 0
    try:
        a, b = (Image.open(r.folder / (n + ".png")).convert("L") for n in (one, two))
        return round(ImageStat.Stat(ImageChops.difference(a, b)).mean[0], 1)
    except (OSError, ValueError) as e:
        return r.stop("the pictures %s and %s can't be compared: %s" % (one, two, e)) or 0


# --- moving and seeing --------------------------------------------------------------------------------


def go_to(r):
    p = lib(r)
    y = p.calm(r)
    f = p.first(r)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen")
    page(r, WORLD)
    want = (f.X - 6, y + 0.3, f.Z)
    r.g.run('set %s "%.1f, %.1f, %.1f"' % ((path(r, "_goText"),) + want), "wait 0.5")
    r.read("Go to with a place typed: may ENTER go there", "True", get(r, "_goReady"), lambda v: v == "True")
    r.shot("goto")
    r.g.run("call " + path(r, "GoToTyped"), "wait 2")
    r.read("ENTER: metres from the place, is the menu still open", "under 1, False", [round(p.flat(p.here(r), want), 2), answer(r, path(r, "Host.AnyPanelOpen"))],
           lambda v: v[0] < 1 and v[1] == "False")
    page(r, WORLD)
    r.g.run('set %s "1 2"' % path(r, "_goText"), "wait 0.5")
    r.read("two numbers alone: may ENTER go there", "False", get(r, "_goReady"), lambda v: v == "False")
    r.look("Go to: a whole place, then two numbers in red (GO shows only while the field has the keyboard: the line by hand)", "goto", r.shot("goto-bad"))
    r.g.run('set %s ""' % path(r, "_goText"))
    closed(r)
    typed = "goto %.1f %.1f %.1f" % (f.X, y + 0.3, f.Z)
    r.shared("pages").typed(r, typed)
    r.g.run("wait 1.5")
    r.read("`%s` typed in the command line: metres from there" % typed, "under 1", round(p.flat(p.here(r), (f.X, 0, f.Z)), 2), lambda v: v < 1)
    r.by_hand("Views > WORLD, Go to: a click in the field, a whole place typed: GO in yellow at its end. Then with a place inside a cave (paste it as (x, y, z)), then one on the surface: he stands there, cave light and ground right both ways")


def fullbright(r):
    lib(r).calm(r)
    day = r.g.get(*DAY.split(" "))
    r.undo("set %s %s" % (DAY, day))
    level = get(r, "_brightLevel")
    r.undo("set %s %s" % (path(r, "_brightLevel"), level))
    if get(r, "_brightOn") == "True":
        r.stop("Fullbright is on before the step")
    r.g.run("tab close", "set %s 180" % DAY, "wait 3")
    r.shot("night-off")
    r.undo("set %s false" % path(r, "_brightOn"))
    r.g.run("call " + path(r, "ToggleFullbright"))
    for n in (0, 60, 100):
        r.g.run("set %s %d" % (path(r, "_brightLevel"), n), "wait 0.6")
        r.shot("night-%d" % n)
    r.g.run("call " + path(r, "ToggleFullbright"), "wait 0.6")
    r.shot("night-again")
    r.read("night, how light the picture is (0 to 255): off, Fullbright at 0, 60, 100, off again", "never darker than off, lighter each time, back at the end",
           [grey(r, "night-" + n) for n in ("off", "0", "60", "100", "again")], lambda v: v[0] <= v[1] < v[2] < v[3] and abs(v[4] - v[0]) <= 3)
    r.look("the same night: off, 0, 60, 100", "night-off", "night-0", "night-60", "night-100")


def fly(r, *metres):
    """Noclip's own flight by so much, in one go; where he is a second later (still in flight)."""
    r.g.run("call %s 0 0 %.1f,%.1f,%.1f" % ((path(r, "_noclip.Fly"),) + metres), "wait 1")
    return lib(r).here(r)


def noclip(r):
    p = lib(r)
    y = p.calm(r)
    f = p.first(r)
    on = lambda: get(r, "NoclipOn")
    r.g.run("tab close", "call " + path(r, "ToggleNoclip"), "wait 0.6")
    if on() != "True":
        r.stop("noclip did not start: %s" % get(r, "_status"))
    r.undo("call " + path(r, "EndNoclip") + ' "the step ended"', "wait 1")
    r.look("noclip: its name at the top, the keys with SCROLL SPEED at the foot", r.shot("noclip"))
    a = p.here(r)
    r.g.run("wait 1.5")
    r.read("noclip, nothing pressed for 1.5 s: metres he moved", "0", round(e2e.dist(a, p.here(r)), 2), lambda v: v < 0.05)
    up = fly(r, 0, 6, 0)
    r.read("flown 6 m up by the flight's own method, 1 s later: metres above the start, is noclip on", "6, True", [round(up[1] - a[1], 1), on()], lambda v: abs(v[0] - 6) < 0.2 and v[1] == "True")
    page(r, WORLD)
    r.look("Views > WORLD in flight: Noclip ticked, the rest as before", r.shot("noclip-page"))
    closed(r)
    r.g.run("call " + path(r, "ToggleNoclip"), "wait 3")
    r.read("noclip off 6 m up, 3 s later: is it on, metres above the ground", "False, under 0.5", [on(), round(p.here(r)[1] - y, 2)],
           lambda v: v[0] == "False" and abs(v[1]) < 0.5)
    r.by_hand("noclip with the keys and the mouse: W A S D, up and down, the wheel for the speed; through a roof into a cave, ESC there and on the surface: he stands free")
    r.g.run("tp %.2f %.2f %.2f 270" % (f.X, y + 0.2, f.Z))


# --- the filter --------------------------------------------------------------------------------------


def shapes(r):
    p = lib(r)
    y = p.calm(r)
    f = p.first(r)
    if get(r, "_excludeText") not in ("", "null"):
        r.stop("shapes are hidden already (Views > WORLD, Filter): clear them first")
    r.set(VIEWS, "_draw.ShowColliders", "true")
    r.undo("call " + path(r, "ClearHidden"))
    r.undo("call " + path(r, "EndNoclip") + ' "the step ended"', "wait 1")
    aimed = ""
    for yaw in (270, 300, 330, 0, 30, 60, 90, 120, 150, 180, 210, 240):   # until something stands in the middle of the picture
        r.g.run("tab close", "tp %.2f %.2f %.2f %d" % (f.X, y + 0.2, f.Z, yaw), "wait 0.6", "call " + path(r, "ToggleNoclip"), "wait 1.2")
        aimed = get(r, "_aimLabel.text")
        if aimed not in ("", "null"):
            break
        r.g.run("call " + path(r, "ToggleNoclip"), "wait 0.4")
    else:
        r.stop("no shape stood under the crosshair in twelve directions")
    hidden = lambda: int(get(r, "_shapesHidden"))
    r.shot("aim")
    said = answer(r, path(r, "HideAimed"), "wait 1.2")
    r.read("the shape under the crosshair hidden: its name, how many are hidden", "hid %s, 1" % aimed, [said, hidden()], lambda v: v == ["hid " + aimed, 1])
    r.look("the white shape '%s', then the same view without it: every other shape still there" % aimed, "aim", r.shot("aim-hidden"))
    page(r, WORLD)
    r.look("Views > WORLD: the Filter row says 1 HIDDEN", r.shot("filter-row"))
    r.g.run("call " + path(r, "OpenFilter"), "wait 1")
    r.look("the FILTER panel: LARGEST DRAWN and HIDDEN with the one row, CLEAR ALL", r.shot("panel"))
    r.set(VIEWS, "_draw.ShowColliders", "false")
    r.set(VIEWS, "_draw.ShowTriggers", "false")
    r.g.run("wait 1.5")
    shown = r.shared("pages").take(r, "panel-empty")
    why = get(r, "_largestReason.text")
    r.read("Colliders and Triggers off, the panel open: the reason in place of the largest shapes, is it on the screen", "a sentence, yes",
           [why, "no" if r.shared("pages").says(shown, why) else "yes"], lambda v: len(v[0]) > 5 and v[1] == "yes")
    r.look("the panel with nothing drawn: a grey reason where the largest shapes were", "panel-empty")
    r.set(VIEWS, "_draw.ShowColliders", "true")
    r.g.run('call %s "the step"' % path(r, "LeaveFilterMode"), "wait 0.5")
    back = answer(r, path(r, "UndoHide"), "wait 1.2")
    r.read("UNDO: what it brings back, how many are hidden", "shown again ..., 0", [back, hidden()], lambda v: v[0].startswith("shown again") and v[1] == 0)
    r.look("the shape is back", "aim", r.shot("aim-back"))
    r.g.run("call " + path(r, "OpenFilter"), "wait 1.2")
    why = get(r, "_hiddenReason.text")
    r.read("the panel with no shape hidden: HIDDEN's reason, is it on the screen", "Nothing hidden., yes",
           [why, "no" if r.shared("pages").says(r.shared("pages").take(r, "panel-none"), why) else "yes"], lambda v: v == ["Nothing hidden.", "yes"])
    r.g.run('call %s "the step"' % path(r, "LeaveFilterMode"), "wait 0.5")


def moving(r):
    p = lib(r)
    p.calm(r)
    r.set(VIEWS, "_draw.ShowColliders", "true")
    r.undo("call " + path(r, "ClearHidden"))
    for _ in range(9):   # right after a load no animal is there yet
        found = [l for l in r.g.run("type CapsuleCollider 250 max=300")[0].lines if re.search(r"mutant|animal|deer|rabbit|lizard|raccoon|boar|squirrel|turtle|tortoise|goose", l, re.I)]
        if found:
            break
        r.g.run("wait 10")
    alone = not found   # no animal about: the player's own shape moves as well
    if alone:
        found = [l for l in r.g.run("type CapsuleCollider 3 max=10")[0].lines if re.search(r"\bplayer\b", l, re.I)]
    m = re.search(r"#-?\d+", found[0]) if found else None
    if not m:
        return r.stop("no cannibal, animal or player with a capsule was found")
    who = "the player's own" if alone else "a creature's"
    print("the one that moves:", found[0])
    r.g.run('call %s %s "one that moves"' % (path(r, "HideShape"), m.group(0)), "wait 0.5")
    place = lambda: e2e.parse_vec(r.g.get(m.group(0), "Transform.position"))
    a = place()
    r.g.run(*(["axis Vertical 1 2"] if alone else []), "wait 8")
    moved = round(e2e.dist(a, place()), 1)
    if moved < 0.5:
        r.stop("it stood still, so this says nothing: play the step again")
    r.read("%s shape hidden, 8 s later (it went %.1f m): hidden by its object" % (who, moved), "1", int(get(r, "_objHides.Count")), lambda v: v == 1)
    r.by_hand("noclip beside a walking animal with Colliders on: hide its shape by MOUSE 1; it stays away while the animal walks on")


def black_boxes(r):
    p = lib(r)
    p.calm(r)
    r.shared("14_cave_doors").walk_in(r)
    r.shared("14_cave_doors").through(r)
    for _ in range(10):   # the boxes come with the cave's props, which stream in
        r.g.run("wait 2")
        boxes = r.g.run("inspect Cave_Blockers", errors_ok=True)[0]
        if not boxes.error:
            break
    print("Cave_Blockers:", boxes.error or boxes.lines[:3])
    if get(r, "HiddenOn", "caveblockers") == "True":
        r.stop("the black boxes are hidden before the step")
    r.undo("call %s false" % path(r, "SetHidden", "caveblockers"))
    count = lambda: int(r.g.get(BOXES, "Hidden"))
    r.g.run("call %s true" % path(r, "SetHidden", "caveblockers"), "wait 3")
    r.read("on the cave's floor, Hide black boxes on: boxes hidden", "1 or more", count(), lambda v: v > 0)
    r.g.run("call %s false" % path(r, "SetHidden", "caveblockers"), "wait 1")
    # noclip out of the cave is outside it for the game, which takes the boxes away: the freecam leaves him inside. From
    # inside the cave's rock hides them, from right above the hill does: the first place of these whose picture changes.
    x, y, z = p.here(r)
    r.shared("19_in_the_world").fly(r)
    seen = {}
    for name, pose in (("under", (x, y - 15, z, -60, 0)), ("deep", (x, y - 40, z, -60, 0)), ("west", (x - 40, y - 10, z, -10, 90)), ("east", (x + 40, y - 10, z, -10, 270)),
                       ("south", (x, y - 10, z - 40, -10, 0)), ("north", (x, y - 10, z + 40, -10, 180))):
        r.g.run("call %s %.1f,%.1f,%.1f %d %d" % ((path(r, "_freeCam.Place"),) + pose), "wait 1")
        if r.g.get(p.ME, "IsInCaves") != "True" or r.g.run("inspect Cave_Blockers", errors_ok=True)[0].error:
            r.stop("the cave's black boxes are gone with the freecam outside its rock")
        with_them = r.shot("boxes-" + name)
        r.g.run("call %s true" % path(r, "SetHidden", "caveblockers"), "wait 2")
        n, without = count(), r.shot("boxes-%s-hidden" % name)
        r.g.run("call %s false" % path(r, "SetHidden", "caveblockers"), "wait 1")
        seen[name] = changed(r, with_them, without)
        print(name, pose, "hidden:", n, "changed:", seen[name])
        if seen[name] >= SLAB:
            break
    if seen[name] < SLAB:
        return r.stop("no black box is in the picture from any of the places tried (mean change of a pixel: %s), so nothing is shown" % seen)
    r.read("the freecam outside the cave's rock (%s), Hide black boxes on: boxes hidden, mean change of a pixel" % name, "1 or more, %d or more of 255" % SLAB, [n, seen[name]], lambda v: v[0] > 0 and v[1] >= SLAB)
    r.look("there: black slabs, then the cave's rock without them", with_them, without)
    back = r.shot("boxes-back")
    # grass moves between two pictures (7.3 once): it is as the first picture when it is far nearer to it than to the one without them
    r.read("off again: boxes hidden, mean change against the first picture, against the one without them", "0, the first under %d and under half the second" % (2 * SLAB),
           [count(), changed(r, with_them, back), changed(r, without, back)], lambda v: v[0] == 0 and v[2] >= SLAB / 2 and v[1] < min(2 * SLAB, v[2] / 2))
    r.look("off again: the slabs are back", with_them, back)
    r.by_hand("the same at the labs: noclip through a wall of the endgame's lab, Views > WORLD > Hide black boxes on and off")


# --- the pages ---------------------------------------------------------------------------------------


def run_lines(r):
    m = r.shared("pages")
    lib(r).calm(r)
    if get(r, "_showLines", "practicerun") != "True":
        r.set("practicerun", "_showLines", "true")
    got = m.beside(r, "views-lines", ["LINES", "THIS RUN", "COMPARED RUN", "MORE LINES"], module=VIEWS, then=lambda: r.g.run("set %s %d" % (path(r, "_page"), LINES), "wait 0.6"))
    shown = m.texts_of(got[m.BIG])
    r.read("RUN LINES: which of the mock's rows are missing", "none", [w for w in ("WIDTH", "OPACITY", "BEHIND SCENERY", "LIVE LINE", "KEEP AFTER FINISH", "KEEP AFTER FAIL", "COLOUR", "NEXT SECONDS ONLY",
                                                                                 "GHOST", "CHECKPOINTS", "BEST", "LAST", "BEST SEGMENTS", "PREVIEW") if w not in shown], lambda v: v == [])
    page(r, LINES)
    r.set("practicerun", "_lineBySpeedCfg.Value", "true")
    r.g.run("wait 0.5")
    r.look("the Colour row on BY SPEED: a short bar with the speed's colours left of its words (none on ONE)", r.shot("lines-by-speed"))
    closed(r)


def live_line(r):
    lib(r).calm(r)
    r.option("views.thisrun.keepdone", "off")
    page(r, LINES)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen")
    for on in ("on", "off"):
        r.option("views.thisrun.live", on)
        r.g.run("wait 0.6")
        r.shot("live-" + on)
    r.look("the PREVIEW with Live line on, then off: this run's line reaches part of the way, then is gone", "live-on", "live-off", crop=(0.6, 0.1, 1, 0.9))
    r.by_hand("the mouse on Live line: its tip says in plain words what it does")


def replay_page(r):
    m, p = r.shared("pages"), lib(r)
    got = m.beside(r, "views-replay", ["CAMERA", "BUILDINGS", "EVENTS"], module=VIEWS, then=lambda: r.g.run("set %s %d" % (path(r, "_page"), REPLAY), "wait 0.6"))
    r.read("REPLAY: a WATCH row", "none", [t for t in m.texts_of(got[m.BIG]) if "WATCH" in t], lambda v: v == [])
    closed(r)
    p.run_of(r, SPOT, state=False)
    s = r.shared("practice_page")
    s.show(r, SPOT)
    r.g.run("wait 1.5")
    s.call(r, "PickAttempt", s.handle(r, "_timesAttempts[0]"))
    shown = s.frame(r, "watch")
    r.read("Practice, TIMES, an attempt picked: WATCH at the foot", "once", len([t for t in s.texts(shown) if t.upper() == "WATCH"]), lambda v: v == 1)
    p.ends_with_step(r)
    s.call(r, "WatchPicked")
    r.until("the replay begun there", lambda: p.on(r), 60)
    r.read("ENTER's own method there: is a replay on", "True", str(p.on(r)), lambda v: v == "True")
    p.leave(r)


def drag(r):
    """T-1001 with a real mouse: held down on a slider and moved, a picture before the button goes up."""
    m = r.shared("pages")
    lib(r).calm(r)
    r.window(*m.BIG)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen")
    r.option("views.compared.ghost", "on")   # REPLAY's preview has something to fade
    for n, label, value, sid in ((LINES, "Width", "LineWidthNow", "views.lines.width"), (LINES, "Opacity", "LineOpacityNow", "views.lines.opacity"),
                                 (LINES, "Next seconds only", "LineAhead", None), (REPLAY, "Opacity", "ReplayOpacityNow", "views.replay.opacity")):
        name = "drag-%d-%s" % (n, label.split()[0].lower())
        read = (lambda: float(get(r, value, "practicerun"))) if value == "LineAhead" else (lambda: number(answer(r, path(r, value, "practicerun"))))
        if sid:
            r.option(sid, "%g" % read())   # as it is: back when the step ends
        else:
            r.set("practicerun", "_lineAheadOn.Value", "true")
            r.set("practicerun", "_lineAhead.Value", get(r, "_lineAhead.Value", "practicerun"))
        page(r, n)
        shown = m.take(r, name + "-before")
        row = [t[0] for t in shown.texts() if t[0].text == label]
        mid = row[0].ink[1] + row[0].ink[3] / 2 if row else 0
        tracks = [f.ink for f in shown.rows if f.kind == "fill" and f.ink[3] <= 8 and 40 <= f.ink[2] <= 400 and abs(f.ink[1] + f.ink[3] / 2 - mid) < 8 and row and f.ink[0] > row[0].ink[0]]
        if not tracks:
            return r.stop("the slider of %s was not found on the page" % label)
        x, y, w, h = max(tracks, key=lambda t: t[2])
        hold = threading.Thread(target=lambda: r.real("click", 0, int(x + w * 0.3), int(y + h / 2), "left", 8))
        hold.start()
        r.g.run("wait 1")
        first = read()
        r.shot(name + "-pressed")     # the value the drag begins at, not the page's own before it
        r.real("move", 0, 8, int(w * 0.06), 0, 0.05)
        r.g.run("wait 0.5")
        then = read()
        r.shot(name + "-held")
        up = not hold.is_alive()
        hold.join()
        if up:
            r.stop("the button was up before the picture was taken")
        r.read("%s dragged right, the button still down: its value before, now" % label, "higher now", [first, then], lambda v: v[1] > v[0])
        r.look("%s: the PREVIEW as the drag begins, and further right with the button still down: it follows" % label, name + "-pressed", name + "-held", crop=(0.55, 0.1, 1, 0.95) if n == LINES else (0.2, 0.1, 0.65, 0.95))


LEFT = {"T-0763": "WORLD beside its mock (round 53)", "T-0824": "the trigger samples: WORLD has no PREVIEW since the filter moved out (author, 2026-12-22), close it as gone"}

STEPS = [
    ("1", "Go to", ["T-0451"], go_to, False),
    ("2", "Fullbright", ["T-0451"], fullbright, False),
    ("3", "noclip", ["T-0451"], noclip, False),
    ("4", "the filter: hide one, bring it back", ["T-1066", "T-0823"], shapes, False),
    ("5", "a shape that moves", ["T-1066"], moving, False),
    ("6", "the black boxes", ["T-1072"], black_boxes, False),
    ("7", "RUN LINES beside its mock", ["T-0763", "T-0901"], run_lines, False),
    ("8", "Live line in the preview", ["T-1002"], live_line, False),
    ("9", "REPLAY beside its mock, WATCH in Practice", ["T-0763", "T-0981", "T-0824"], replay_page, False),
    ("10", "real drags", ["T-1001"], drag, True),
]
