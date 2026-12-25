"""Round 12 of the test plan (final-test-plan.md): spot files that are busy, copied or read-only (T-1383, T-1422).
Played by scripts/play-round.py. The overlay's folder comes back whole; only the game's restarts take time."""
import re
import subprocess
import time

import e2e

NAME = "spot files that are busy or copied"
FILES = "both"
START = "title"
SITE = {}
ONLINE = {"s-00000000ac%02d" % i: "zz file %d" % i for i in (1, 2, 3)}
SPOTS = {sid: "ForestOverlay segment 1\nexported = 2026-12-24 08:00:00\nplugin   = website\n\n[segment]\nid       = %s\nname     = %s\ncategory = Website\n"
              "spawn    = 650.00 95.15 -693.00 270.00 0.00\nstart    = event first-input\nend      = box 638 95.05 -693.00 3 60 60\n" % (sid, name)
         for sid, name in ONLINE.items()}

ME = "static:TheForest.Utils.LocalPlayer"
OLD = ["e2e-r12-own%d" % i for i in (1, 2, 3)]
TIMES, OTHER, LAB, LAB_LOAD = "e2e-r12-times", "e2e-r12-other", "e2e-r12-lab", "e2e-r12-lab-load"
LEGACY = e2e.CONFIG / "locations" / "my-spots.txt"
HUD = e2e.CONFIG / "hud"


def files(r):
    return r.shared("files")


def first(r):
    return r.load("08_first_move")


def here(r):
    return e2e.parse_vec(r.g.get("player", "Transform.position"))


def world(r):
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)
    r.cheats(GodMode=True, NoEnemies=True)
    return r.shared("05_clock_start").on_place(r)


def own(r, *ids):
    """[the ids in the list, those in my-segments.txt], as counts."""
    x = files(r)
    return [len(x.in_list(r, *ids) or []), len(x.in_file(x.OWN, *ids))]


def shown(r, title):
    """Is a spot of that name in the list?"""
    return "'%s'" % title in "\n".join(r.g.run("spots")[0].lines)


# --- the file at the start ----------------------------------------------------------------------------


def at_start(r):
    """5ff3bf93 held at the start, b9b16b43 a copy beside it, 6fd97d02 an old locations line."""
    x = files(r)
    held = x.Held(x.OWN)

    def before():
        x.SEGMENTS.mkdir(exist_ok=True)
        x.OWN.write_text("".join(x.entry(s) for s in OLD), encoding="utf-8")
        held.open()
    try:
        r.restart_game(before)
        r.read("my-segments.txt held at the start: its spots in the list", "0 of 3 (it could not be read)", len(x.in_list(r, *OLD) or []) if r.g.run("spots")[0].lines else None, lambda v: v == 0)
    finally:
        held.close()
    world(r)
    new = x.save_spot(r)
    r.read("the file free, F6: the three old spots and the new one in the list, in the file", "4, 4", own(r, *(OLD + [new])), lambda v: v == [4, 4])

    def copy():
        (x.SEGMENTS / "my-segments - Copy.txt").write_bytes(x.OWN.read_bytes())
        LEGACY.parent.mkdir(exist_ok=True)
        LEGACY.write_text("Caves | Old spot | 1 | 2 | 3 | 90\n", encoding="utf-8")
    r.restart_game(copy)
    world(r)
    newer = x.save_spot(r)
    r.read("a copy 'my-segments - Copy.txt' beside it, F6: all spots in the list, in my-segments.txt", "5, 5", own(r, *(OLD + [new, newer])), lambda v: v == [5, 5])
    if not shown(r, "Old spot"):
        r.stop("the line in locations/my-spots.txt gave no spot 'Old spot'")
    m = re.search(r"(?m)^\s*(\S+)  'Old spot'", "\n".join(r.g.run("spots")[0].lines))
    r.g.run("select " + m.group(1), "wait 0.3", "call " + x.practice(r, "Delete"), "wait 1")
    if shown(r, "Old spot"):
        r.stop("the old spot was not deleted")
    r.restart_game(lambda: (x.SEGMENTS / "my-segments - Copy.txt").unlink())
    r.read("the old spot of locations/ deleted, the game started again: is it back", "no", "yes" if shown(r, "Old spot") else "no", lambda v: v == "no")
    r.read("the spots after both restarts: list, file", "5, 5", own(r, *(OLD + [new, newer])), lambda v: v == [5, 5])


def not_deleted(r):
    """65e172de and T-1562: a delete that could not be written."""
    x, g = files(r), r.g

    def before():
        x.SEGMENTS.mkdir(exist_ok=True)
        x.OWN.write_text(x.entry(TIMES) + x.entry(OTHER), encoding="utf-8")
    r.restart_game(before)
    world(r)
    x.finished(r, TIMES, 2)
    names = lambda: [p.name.replace(".fpk", "") for p in x.runs(TIMES)]   # packed a while after the finish
    was = names()
    g.run("select " + TIMES, "wait 0.3")
    with x.read_only(x.OWN):
        g.run("call " + x.practice(r, "Delete"), "wait 0.5")
        r.read("my-segments.txt read-only, a spot with two runs deleted: what the page says; in the list; its runs", "Delete not saved., 1, 2",
               [x.get(r, "practice", "_status").strip('"'), len(x.in_list(r, TIMES) or []), len(x.runs(TIMES))], lambda v: v == ["Delete not saved.", 1, 2])
        r.read("the picked spot; .tmp and .bak files beside it", TIMES + ", none", [x.get(r, "practice", "_selected.Id").strip('"'), ", ".join(x.leftovers(x.SEGMENTS)) or "none"],
               lambda v: v == [TIMES, "none"])
    x.save_spot(r)
    r.restart_game()
    r.read("writable again, F6, the game started again: both spots in the list, in the file; the runs", "2, 2, the same two", own(r, TIMES, OTHER) + [names() == was],
           lambda v: v == [2, 2, True])
    g.run("select " + TIMES, "wait 0.3", "call " + x.practice(r, "Delete"), "wait 0.5")
    r.restart_game()
    r.read("deleted for real, the game started again: in the list, in the file; its runs", "0, 0, 0", own(r, TIMES) + [len(x.runs(TIMES))], lambda v: v == [0, 0, 0])


def hud_held(r):
    """cc3b4ba4: a HUD profile that could not be read is never written over."""
    x, g = files(r), r.g
    opacity = g.mod("runtimer") + "._panelOpacity.Value"
    g.run("setting edit.timer.backdrop 30", "wait 2")
    found = [p for p in HUD.glob("*.txt") if p.stem == g.get(e2e.PLUGIN, g.mod("mainwindow") + ".Host.Hud.Widgets._activeCfg.Value").strip('"')]
    if not found or abs(float(g.get(e2e.PLUGIN, opacity)) - 0.3) > 0.001:
        r.stop("the HUD profile in use has no file, or the timer's backdrop did not change")
    profile = found[0]
    held, kept = x.Held(profile), []

    def before():
        kept.append(profile.read_bytes())
        held.open()
    try:
        r.restart_game(before)
        world(r)
        mark = r.mark()
        g.run("setting edit.timer.backdrop 50", "wait 3")
        r.shot("hud-held")
    finally:
        held.close()
    g.run("wait 4")
    r.read("the HUD profile held at the start, a value changed, then free: the backdrop within 4 s", "0.3, his own", float(g.get(e2e.PLUGIN, opacity)), lambda v: abs(v - 0.3) < 0.001)
    r.read("the log", "HUD profile: %s read now." % profile.stem, (re.findall(r"HUD profile: [^\r\n]* read now\.", r.said(mark)) or ["not said"])[-1], lambda v: profile.stem in v)
    r.read("its file", "as it was", "as it was" if profile.read_bytes() == kept[0] else "changed", lambda v: v == "as it was")
    r.look("the HUD while the file was held, then the own HUD back", "hud-held", r.shot("hud-back"))
    r.by_hand("Edit HUD: drag a placed value and press F2 with the button held; start the game again: it is where it was dropped")


# --- the files of runs --------------------------------------------------------------------------------


def run_files(r):
    """4fa1cb13 started.txt busy, 5b57613e a run that could not be written."""
    x, g = files(r), r.g
    y = world(r)
    f = first(r)
    e2e.segments(r.context(), f.spot(TIMES, f.X, y + 0.1, f.Z) + f.spot(OTHER, f.X, y + 0.1, f.Z))
    x.finished(r, TIMES, 3)
    started = x.runs_folder(TIMES) / "started.txt"
    if not started.exists():
        r.stop("no started.txt in the spot's folder")
    old = int(re.search(r"\d+", started.read_text(encoding="utf-8")).group(0))
    g.run("select " + OTHER, "wait 0.3")
    r.restart_game()
    world(r)
    with x.Held(started):
        g.run("select " + TIMES, "wait 0.5")
    x.finished(r, TIMES)
    r.read("started.txt held as the spot was picked, then a run: the count in the file", "%d" % (old + 1), int(re.search(r"\d+", started.read_text(encoding="utf-8")).group(0)),
           lambda v: v == old + 1)
    folder, user = str(x.runs_folder(TIMES)), subprocess.run(["whoami"], capture_output=True, text=True).stdout.strip()

    def rights(*args):
        done = subprocess.run(["icacls", folder] + list(args), capture_output=True, text=True)
        if done.returncode:
            r.stop("icacls could not change the folder's rights (%d)" % done.returncode)
    n = len(x.runs(TIMES))
    try:
        rights("/deny", user + ":(OI)(CI)(W)")
        f.finish(r.context(), TIMES)
        r.read("writing to the spot's folder forbidden, a run finished: the notice", "RUN NOT SAVED", "RUN NOT SAVED" if x.notice(r, "RUN NOT SAVED") else "none", lambda v: v != "none")
        r.look("RUN NOT SAVED with its reason", r.shot("not-saved"), crop=(0.25, 0.0, 0.75, 0.4))
    finally:
        rights("/remove:d", user)
    if len(x.runs(TIMES)) != n:
        r.stop("the run was written all the same: the folder was not closed to the game")
    g.run("wait 8")
    x.finished(r, TIMES)
    r.read("allowed again, a run finished: the notice; saved runs", "none, %d or more" % (n + 1), ["RUN NOT SAVED" in x.notices(r), len(x.runs(TIMES))], lambda v: v[0] is False and v[1] > n)


def online_update(r):
    """bebdedaf: a spot of the website downloaded in the middle of a run of another."""
    x, g = files(r), r.g
    world(r)
    g.run("call %s %s.WebEnsureFresh" % (e2e.PLUGIN, g.mod("community")))
    r.until("the website's three spots", lambda: x.get(r, "community", "WebSpots.Count") == "3", 40)

    def add(i):
        g.run('call %s %s.WebAdd "@%s::%s.WebSpots[%d]"' % (e2e.PLUGIN, g.mod("community"), e2e.PLUGIN, g.mod("community"), i))
    ids = [x.get(r, "community", "WebSpots[%d].Spot.Id" % i).strip('"') for i in range(3)]
    for i in (0, 1):
        add(i)
        r.until("the download of " + ids[i], lambda: x.in_list(r, ids[i]) and x.get(r, "community", "WebBusy") == "False", 20)
    r.set("practicerun", "_autoRestart.Value", "true")
    clock = lambda name: g.get(e2e.PLUGIN, g.mod("runtimer") + ".Run." + name)
    g.run("tab close", "select " + ids[0], "restart " + ids[0], "wait 0.5", "axis Vertical 1 0.6", "wait 0.7", timeout=200)
    if clock("Recorder.State") != "Running":
        r.stop("the run did not start")
    add(2)
    r.until("the third download", lambda: bool(x.in_list(r, ids[2])), 20)
    r.read("a third spot downloaded in the middle of a run: the clock", "Running", clock("Recorder.State"), lambda v: v == "Running")
    before = here(r)
    g.run("tp 638.5 95.3 -693 270", "wait 6")
    at = here(r)
    print("before the finish", before, "after", at)
    r.read("the finish with auto-restart on: his place 6 s later", "the spot's start, 650 -693", "%.0f %.0f" % (at[0], at[2]), lambda v: e2e.dist((at[0], 0, at[2]), (650, 0, -693)) < 1.5)
    r.read("the run it was: saved runs of the spot", "1", len(x.runs(ids[0])), lambda v: v == 1)


def checkpoint_row(r):
    """2ca23691: the row of the checkpoint restarted from last."""
    x, g, f = files(r), r.g, first(r)
    y = world(r)
    r.set("practicerun", "_cpCapture.Value", "true")
    checks = "\n".join("check    = box %.1f %.2f %.2f 0.2 20 20\nsplit    = Part %d" % (px, y, f.Z, i + 1) for i, px in enumerate((647, 643)))
    a, b = "e2e-r12-cp-a", "e2e-r12-cp-b"
    e2e.segments(r.context(), "".join(f.spot(s, f.X, y + 0.1, f.Z, more=checks) for s in (a, b)))
    field = g.mod("practicerun")
    rows = lambda: [g.get(e2e.PLUGIN, "%s._cpLines[%d].text" % (field, i)).strip('"') for i in (0, 1)]
    for s in (a, b, a):   # walked: a teleport to the end would pass no checkpoint; the first run again, a launch's first capture is so slow that it can miss the second checkpoint
        g.run("tab close", "select " + s, "restart " + s, "wait 0.5", "axis Vertical 1 3", "wait 3.2", "release all", "wait 2", timeout=200)

    def marked():
        """Which rows carry the word; None when a row is empty."""
        texts = usable()
        return ["hotkey" in t for t in texts] if all(texts) else None

    def usable():
        g.run("tab practice", "wait 0.3", "call %s %s.RefreshCheckpointRows" % (e2e.PLUGIN, field), "wait 0.3")
        return rows()
    g.run("select " + a, "restart " + a, "wait 1", timeout=200)
    if any("no state" in t for t in usable()):
        r.stop("the checkpoints have no states: %s" % rows())
    g.run("tab close", "call %s %s.RestartFromCheckpoint 0" % (e2e.PLUGIN, field), "wait 4", timeout=200)
    r.read("RESTART from checkpoint 1 of the first spot: its rows", "(the hotkey's) on the first alone", marked(), lambda v: v == [True, False])
    g.run("tab close", "select " + b, "restart " + b, "wait 1", timeout=200)
    r.read("the second spot: its rows", "on none", marked(), lambda v: v == [False, False])
    g.run("tab close", "call %s %s.RestartFromCheckpointKey" % (e2e.PLUGIN, field), "wait 4", timeout=200)
    at = here(r)
    r.read("the checkpoint key there: his place", "at the latest checkpoint, x 643", round(at[0], 1), lambda v: abs(v - 643) < 2)
    r.read("its rows", "(the hotkey's) on the second alone", marked(), lambda v: v == [False, True])
    g.run("tab close")


# --- a loop, and a start that can't be saved ----------------------------------------------------------


def loop(r):
    """b14bc638: a spot whose end is its start zone says nothing of the end until he comes back to it."""
    f, g = first(r), r.g
    y = world(r)
    text = lambda sid, box: ("[segment]\nid       = %s\nname     = %s\ncategory = e2e\nspawn    = %.2f %.2f %.2f 270 0\nstart    = box %s\n"
                             "end      = box %s\ncheck    = box 600 %.2f %.2f 2 4 2\nsplit    = Far\n" % (sid, sid, f.X, y + 0.1, f.Z, box, box, y, f.Z))
    e2e.segments(r.context(), "\n".join((text("e2e-r12-loop", "644 %.2f %.2f 3 3 6" % (y + 0.5, f.Z)), text("e2e-r12-flat", "644 %.2f %.2f 3 1 6" % (y - 1.8, f.Z)))))
    clock = lambda: g.get(e2e.PLUGIN, g.mod("runtimer") + ".Run.Recorder.State")
    for sid, how, lines in (("e2e-r12-loop", "dropped into the zone from above", ["tp 644 %.2f %.2f 270" % (y + 6, f.Z), "wait 2"]),
                            ("e2e-r12-flat", "walked over a flat zone", ["axis Vertical 1 1.7", "wait 1.9"])):
        g.run("tab close", "select " + sid, "restart " + sid, "wait 1", timeout=200)
        mark = r.mark()
        g.run(*lines)
        if clock() != "Running":
            r.stop("%s: the clock did not start (%s, he stands at %s)" % (how, clock(), here(r)))
        said = lambda: r.said(mark).count("end reached with checkpoint 1")
        first_time = said()
        g.run("tp 638 %.2f %.2f 270" % (y + 0.2, f.Z), "wait 1", "axis Vertical -1 1.5", "wait 1.7")
        r.read("a loop with a checkpoint, %s: 'end reached' in the log, then after coming back without the checkpoint" % how, "0, 1 or more", [first_time, said()],
               lambda v: v[0] == 0 and v[1] >= 1)


def not_moved(r):
    """7d88d83e: SAVE HERE that fails leaves the spot where it was."""
    x, f, g, c = files(r), first(r), r.g, r.shared("05_clock_start")
    y = world(r)
    sid = "e2e-r12-here"
    c.make_state(r, sid, (f.X, y, f.Z), start="manual")
    spawn = lambda: x.get(r, "practice", "_selected.SpawnPosition")
    said = lambda: x.get(r, "practice", "_startStatusLabel.text").strip('"')
    g.run("select " + sid, "wait 0.5")
    was = spawn()
    start = e2e.CONFIG / "savestates" / "segments" / (sid + ".fosave")
    g.run("tp 640 %.2f %.2f 90" % (y + 0.2, f.Z), "wait 1.5")
    with x.read_only(start):
        g.run('call %s "@%s" null' % (x.practice(r, "CaptureStartNow"), x.practice(r, "_selected").replace(" ", "::", 1)), "wait 1", timeout=100)
        r.until("the answer to SAVE HERE", lambda: said() not in ("", "null"), 40)
        r.read("SAVE HERE with the start's file read-only: what the page says, the spot's place", "Not saved: ..., as before", [said()[:10], spawn() == was], lambda v: v == ["Not saved:", True])
    e2e.to_title(r.context())
    g.run("select " + sid, "wait 0.5", 'call %s "@%s"' % (x.practice(r, "CaptureStartState"), x.practice(r, "_selected").replace(" ", "::", 1)), "wait 1")
    r.read("SAVE HERE at the title screen: what the page says, the spot's place", "Load a game first., as before", [said(), spawn() == was], lambda v: v == ["Load a game first.", True])
    e2e.load_slot(r.context(), e2e.SLOT)
    g.run("restart " + sid, "wait 3", timeout=200)
    r.read("the save loaded, RESTART: metres from the spot's old place", "under 1", round(e2e.dist(here(r), (f.X, y, f.Z)), 1), lambda v: v < 1)


# --- a load left half way -----------------------------------------------------------------------------


def left_halfway(r):
    """15e650ff and b81957ef: the title in the middle of a restore. The test save stands in the endgame."""
    g, c, f = r.g, r.shared("05_clock_start"), first(r)
    if e2e.in_game(g):
        e2e.to_title(r.context())
    e2e.load_slot(r.context(), e2e.SLOT)
    r.cheats(GodMode=True, NoEnemies=True)
    inside = lambda: g.get(ME, "IsInEndgame") == "True"
    if not inside():
        r.stop("the test save does not stand in the endgame: this step needs such a save")
    save = here(r)
    g.run("axis Vertical 1 1.2", "wait 1.5")
    lab = here(r)
    if e2e.dist(save, lab) < 1.5:
        r.stop("he could not walk away from the save's place, so the two can't be told apart")
    c.make_state(r, LAB_LOAD, lab, start="manual", load=True)
    c.make_state(r, LAB, lab, start="manual")
    begin = lambda sid: g.run("call %s %s" % (files(r).practice(r, "BridgeRestart"), sid))

    def cut(sid, tries, ready):
        """The restart of the spot left for the title before it is through; False when it never was in time."""
        for wait in tries:
            mark = r.mark()
            begin(sid)
            ready()
            time.sleep(wait)
            e2e.to_title(r.context())
            if "given up - the game was left" in r.said(mark):
                return True
            e2e.load_slot(r.context(), e2e.SLOT)
        return False
    entered = lambda: (time.sleep(3), r.until("the load's game", lambda: e2e.in_game(g), 180))
    if not cut(LAB_LOAD, (0.0, 0.3, 0.8), entered):
        r.stop("the title never came inside the Full load's restore")
    e2e.load_slot(r.context(), e2e.SLOT)
    g.run("wait 3")
    at = here(r)
    r.read("a lab spot's Full load left for the title, the save loaded: metres from the save's place", "under 1 (the spot is %.1f m off)" % e2e.dist(save, lab), round(e2e.dist(at, save), 2),
           lambda v: v < 1)
    surface = lambda: g.run("tp %.1f %.1f %.1f" % (f.X, f.Y + 1, f.Z), "wait 4")

    def quick(what):
        surface()
        if inside():
            r.stop("he is still in the endgame after the teleport to the surface")
        g.run("restart " + LAB, "wait 3", timeout=240)
        at = here(r)
        r.read(what + ": in the endgame, metres from the spot", "True, under 1", [inside(), round(e2e.dist(at, lab), 2)], lambda v: v[0] and v[1] < 1)
    quick("Quick load of the lab spot from the surface")
    quick("a second time")
    r.shot("lab-before")
    surface()
    if not cut(LAB, (0.0, 0.3, 0.8), lambda: None):
        r.stop("the title never came inside the Quick load's restore")
    e2e.load_slot(r.context(), e2e.SLOT)
    r.g.run("set static:Cheats GodMode true")
    quick("the Quick load left for the title, the save loaded, RESTART")
    r.look("the lab's walls and floor are there, as before", "lab-before", r.shot("lab-after"))


STEPS = [
    ("1", "the spots' file held, copied, an old line", ["T-1383", "T-1422"], at_start, False),
    ("2", "a delete that could not be written", ["T-1383", "T-1422"], not_deleted, False),
    ("3", "the HUD's file held at the start", ["T-1422"], hud_held, False),
    ("4", "a busy count, a run that could not be written", ["T-1422"], run_files, False),
    ("5", "a download in the middle of a run", ["T-1383"], online_update, False),
    ("6", "the checkpoint key and another spot", ["T-1383"], checkpoint_row, False),
    ("8", "a loop's start", ["T-1383"], loop, False),
    ("9", "SAVE HERE that fails", ["T-1383"], not_moved, False),
    ("7", "a load left half way", ["T-1422"], left_halfway, False),
]
