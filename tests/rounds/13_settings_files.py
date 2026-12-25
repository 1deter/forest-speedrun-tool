"""Round 13 of the test plan (final-test-plan.md): settings files and an old config. Played by scripts/play-round.py.
The settings and the overlay's folder come back whole. The runner's name of the test config is never read before a made-up one stands there."""
import re
import threading
import time

import e2e
import round_site

NAME = "settings files and an old config"
FILES = "both"
START = "title"
SITE = {}

HUD = e2e.CONFIG / "hud"
KEPT = e2e.CONFIG / "hud-before-fresh-slate"
SHIFT, F7 = "2A", "41"


def files(r):
    return r.shared("files")


def setting(r, path):
    return r.g.get(e2e.PLUGIN, r.g.mod("settings") + "." + path)


def widgets(r):
    return "%s %s.Host.Hud.Widgets." % (e2e.PLUGIN, r.g.mod("mainwindow"))


def backdrop(r):
    return float(r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + "._panelOpacity.Value"))


def profile(r):
    """The file of the HUD profile in use."""
    name = r.g.get(e2e.PLUGIN, r.g.mod("mainwindow") + ".Host.Hud.Widgets._activeCfg.Value").strip('"')
    path = HUD / (name + ".txt")
    if not path.exists():
        r.stop("the HUD profile in use has no file")
    return path


# --- typing on Settings -------------------------------------------------------------------------------


def typing(r):
    """aa25a244: what was typed stays when the window closes or another tab opens; ESC puts the old value back."""
    g, mod = r.g, r.g.mod("settings")
    name = lambda: g.get(e2e.PLUGIN, g.mod("runtimer") + ".RunnerNameShown").strip('"')
    held = lambda: g.get(e2e.PLUGIN, mod + ".Host.Hotkeys.HoldSeconds.Value")

    def write(kind, start, text):
        g.run("tab settings", "wait 0.4", 'call %s %s.BeginEdit %d "%s"' % (e2e.PLUGIN, mod, kind, start), 'call %s %s._caret.Put "%s"' % (e2e.PLUGIN, mod, text),
              "call %s %s.Typed" % (e2e.PLUGIN, mod), "wait 0.3")
        if setting(r, "_caret.Id") != str(kind):
            r.stop("no value is being typed on Settings")
    write(1, "zz", "zz one")
    g.run("tab close", "wait 0.5", "tab settings", "wait 0.5")
    r.read("a name typed, the window closed and opened: the name", "zz one", name(), lambda v: v == "zz one")
    write(1, "zz one", "zz two")
    g.run("tab practice", "wait 0.5", "tab settings", "wait 0.5")
    r.read("typed, another tab opened: the name", "zz two", name(), lambda v: v == "zz two")
    write(1, "zz two", "zz three")
    g.run("call %s %s.CancelEdit" % (e2e.PLUGIN, mod), "wait 0.5")
    r.read("typed, then ESC's own method: the name", "zz two", name(), lambda v: v == "zz two")
    write(2, held(), "0.7")
    g.run("tab close", "wait 0.5")
    r.read("KEYS > Hold for typed, the window closed", "0.7", float(held()), lambda v: abs(v - 0.7) < 0.001)
    r.by_hand("ESC pressed while a name is typed: the old name is back and the window stays open (its method was called here)")


# --- the HUD profile -----------------------------------------------------------------------------------


def hud_files(r):
    """c15657f8 a crash while it is saved; T-1620 a profile from before a value was there."""
    x, g = files(r), r.g
    g.run("setting edit.timer.backdrop 30", "wait 2")
    path = profile(r)
    r.restart_game()
    r.read("a HUD value changed, the game started again: the value; what else lies in the hud folder", "0.3, only .txt files",
           [round(backdrop(r), 3), ", ".join(p.name for p in HUD.iterdir() if p.suffix != ".txt") or "only .txt files"], lambda v: v == [0.3, "only .txt files"])

    def crash():
        path.rename(path.with_name(path.name + ".bak"))
    r.restart_game(crash)
    text = e2e.LOG.read_text(encoding="utf-8", errors="replace")
    want = "HUD profile: %s: put the previous copy back" % path.name
    r.read("only its .bak left at the start: the value; the log", "0.3, '%s'" % want, [round(backdrop(r), 3), want in text], lambda v: v == [0.3, True])

    shown = "@HUD.ShowRunTimer"

    def older():
        lines = path.read_text(encoding="utf-8-sig").splitlines()
        path.write_text("\n".join(l for l in lines if not l.startswith(shown)) + "\n", encoding="utf-8")
        e2e.CFG.write_text(round_site.with_values(e2e.CFG.read_text(encoding="utf-8-sig"), {("HUD", "ShowRunTimer"): "true"}), encoding="utf-8")
    r.restart_game(older)
    m = re.search(r"(?m)^ShowRunTimer = (\w+)", e2e.CFG.read_text(encoding="utf-8-sig"))
    r.read("a profile without the ShowRunTimer line, the config says true: the config after the start", "true", m.group(1) if m else None, lambda v: v.lower() == "true")


# --- an old config --------------------------------------------------------------------------------------


def fresh_slate(r):
    x, g = files(r), r.g
    # the runner's own texts round Speed
    speed = 'call %s_layout.SetText ShowSpeed "%s" "%s"'
    g.run(speed % (widgets(r), "Pace ", " u"), "set %s_dirty true" % widgets(r), "setting edit.timer.backdrop 30", "wait 2")
    path = profile(r)
    own = lambda text: re.findall(r"(?m)^.*Pace .*$", text)
    line = own(path.read_text(encoding="utf-8-sig"))
    if not line:
        r.stop("the texts of Speed did not reach the profile's file")
    r.restart_game()
    r.read("own texts round Speed, the game started again: their line in the profile", line[0].strip(), (own(path.read_text(encoding="utf-8-sig")) or ["gone"])[0].strip(), lambda v: v == line[0].strip())
    if x.notice(r, "NEW LOOK", 1):
        r.stop("NEW LOOK shows on a config that had it already")

    def old_config():
        e2e.CFG.write_text(round_site.with_values(e2e.CFG.read_text(encoding="utf-8-sig"), {("General", "FreshSlate"): "0"}), encoding="utf-8")
    r.restart_game(old_config)
    seen = x.notice(r, "NEW LOOK", 8)
    since = time.time()
    r.read("[General] FreshSlate = 0, start: the notice at the title screen", "NEW LOOK", "NEW LOOK" if seen else "none", lambda v: v == "NEW LOOK")
    if seen:
        r.look("NEW LOOK with its line, the title line whole", r.shot("new-look"))
        while x.notice(r, "NEW LOOK", 0) and time.time() - since < 20:
            time.sleep(0.2)
        r.read("seconds it stayed from when it was first read (up to 3 s after it came)", "6 to 12", round(time.time() - since, 1), lambda v: 6 <= v <= 12)
    kept = [p for p in e2e.CONFIG.glob(KEPT.name + "*") if (p / path.name).exists()]
    r.read("the old profile is kept with its texts; the backdrop now", "yes, not 0.3 any more",
           [bool(kept) and line[0].strip() in (kept[0] / path.name).read_text(encoding="utf-8-sig"), round(backdrop(r), 3)], lambda v: v[0] is True and v[1] != 0.3)
    m = re.search(r"(?m)^FreshSlate = (\d+)", e2e.CFG.read_text(encoding="utf-8-sig"))
    r.read("FreshSlate in the config", "1", m.group(1) if m else None, lambda v: v == "1")
    r.restart_game()
    r.read("the next start: NEW LOOK", "none", "NEW LOOK" if x.notice(r, "NEW LOOK", 6) else "none", lambda v: v == "none")
    r.look("the title line: the version and nothing under it", r.shot("title-line"), crop=(0.0, 0.0, 0.5, 0.3))


# --- a key pair, real keys -------------------------------------------------------------------------------


def key_pair(r):
    """aaf39386: Paint on Shift + F7 and switched off, Go to spot on F7."""
    g, f = r.g, r.load("08_first_move")
    if not e2e.in_game(g):
        e2e.load_slot(r.context(), e2e.SLOT)
    r.cheats(GodMode=True, NoEnemies=True)
    y = r.shared("05_clock_start").on_place(r)
    sid = "e2e-r13-key"
    e2e.segments(r.context(), f.spot(sid, f.X, y + 0.1, f.Z))
    place = r.shared("06_timer").binding
    r.set("mainwindow", place(r, "paint.paint") + ".Entry.Value", "LeftShift + F7")
    r.set("mainwindow", place(r, "practice.goToSpot") + ".Entry.Value", "F7")
    r.undo('call %s %s.Execute "set feature paint on" true' % (e2e.PLUGIN, g.mod("commandline")))
    here = lambda: e2e.parse_vec(g.get("player", "Transform.position"))

    def painted():
        return int(files(r).get(r, "paint", "Current.Count"))

    def both():
        """[metres from the spot, new dots of paint] after Shift + F7, from 5 m away."""
        g.run("release all", "tab close", "select " + sid, "tp %.1f %.2f %.1f" % (f.X + 5, y + 0.3, f.Z), "wait 1.5", 'axis "Mouse Y" -1 0.07', "wait 0.3")
        dots = painted()
        shift = threading.Thread(target=lambda: r.real("key", 0, SHIFT, 1.6))
        shift.start()
        time.sleep(0.8)
        r.real("key", 0, F7, 0.4)
        shift.join()
        g.run("wait 1.5")
        return [round(e2e.dist(here(), (f.X, y, f.Z)), 1), painted() - dots]
    g.run('call %s %s.Execute "set feature paint off" true' % (e2e.PLUGIN, g.mod("commandline")), "wait 0.5")
    r.read("Paint on Shift + F7 and switched off, Shift held and F7 pressed: metres from the spot, dots painted", "under 1 (F7 goes to it), 0", both(), lambda v: v[0] < 1 and v[1] == 0)
    g.run('call %s %s.Execute "set feature paint on" true' % (e2e.PLUGIN, g.mod("commandline")), "wait 0.5")
    r.read("Paint switched on, the same keys: metres from the spot, dots painted", "about 5, 1 or more", both(), lambda v: v[0] > 4 and v[1] >= 1)


LEFT = {"T-1053": "the title line with a two-key bind of the window, NEW LOOK beside a second notice"}

STEPS = [
    ("1", "typed values on Settings", ["T-1386"], typing, False),
    ("1h", "the HUD profile's file", ["T-1386"], hud_files, False),
    ("2", "a config from before the new look, own Speed texts", ["T-0756", "T-1053", "T-0928"], fresh_slate, False),
    ("3", "a key pair of a switched-off feature", ["T-1386"], key_pair, True),
]
