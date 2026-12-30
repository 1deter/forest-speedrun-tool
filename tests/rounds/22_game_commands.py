"""Round 22 of the test plan (final-test-plan.md): the game's own console commands on the typed line (T-1443.md 8 to 13 and
15), each offered one once. The world they leave is thrown away: the step ends with a new start of the game, and the game's
own settings in the registry come back with it. Played by scripts/play-round.py."""
import csv
import os
import re
import time

import e2e
import unity_prefs

NAME = "The typed line: the game's own commands"
FILES = "run"
PRACTICE = ("8", "10", "10k", "13t", "11", "13", "15", "9", "9p", "9n")
SITE = {}
TABLE = e2e.ROOT / "tasks" / "notes" / "console-commands-2026-12-22.tsv"
DAY = "static:TheForestAtmosphere"
MADE_UP = "zz-no-such-thing"
BATCH = 8
# Never sent past the first Enter, or not at all: they empty saves, settings and Steam's own counts.
NEVER = ("save", "clearsaveslot", "clearallsettings", "resetstatsandachievements")
# Not sent: each may count as the game's ending on the runner's own Steam account.
ENDING = ("killendboss", "setexitedendgame")
OURS = ("goto", "enemies")   # names we share: the game's come with `game` in front
# They end his life or this start of the game: after all the others, one by one.
LAST = ("hitlocalplayer", "fakehitplayer", "poison", "debugfulldamage", "killmefast", "revivelocalplayer", "killlocalplayer")
# What a command that takes free text gets.
WORDS = {"instancingtestspawn": "2 1 1 1", "setvrrenderscale": "1", "spawnitem": "57", "additem": "57", "removeitem": "57", "spawnpickup": "57", "count": "Camera", "counttag": "Player",
         "placebuiltobjects": "1", "selectblueprint": "Fire", "timescale": "1", "gametimescale": "1", "hitlocalplayer": "5", "setskill": "runtime 10", "setstat": "full", "setrainbonus": "0",
         "setplayervariation": "0", "setplayertshirtmat": "0", "setvariationextra": "Jacket", "addclothingbyid": "1", "findpassenger": "1", "gototag": "Player",
         "sendmessageto": "player " + MADE_UP, "filteraudio": MADE_UP, "setwindintensity": "0.5", "motionblursamples": "8", "setshadowlevel": "3", "setdrawdistance": "3",
         "terrainpixelerror": "5", "targetframerate": "120", "setcurrentday": "3", "getlayerculldistance": "Default", "setlayerculldistance": "Default 0", "cutdowntrees": "count",
         "cutgrass": "2", "growgrass": "2", "logtextures": "1000", "lightingtimeofdayoverride": "off", "forcerain": "sunny", "achievementloglevel": "none", "diagrenderers": ""}
# Is the ground drawn: `terrainrender` writes the first (game-notes, "The terrain is drawn in caves"); the mask is the camera's layers.
GROUND = (("static:UnityEngine.Terrain", "activeTerrain.drawHeightmap"), ("static:UnityEngine.Terrain", "activeTerrain.enabled"), ("static:UnityEngine.Camera", "main.cullingMask"))
# One command of each kind whose doing can be seen: (kind, what should be seen, before the first picture, the lines, seconds
# until the last picture, what takes it back). By day on open ground; some need long: rain comes slowly.
KINDS = (
    ("ground", "the ground is gone", (), ("terrainrender off",), 12, ("terrainrender on",)),
    ("picture", "the picture's colours and glow are plainer", (), ("allowpostprocessing off",), 12, ("allowpostprocessing on",)),
    ("sun", "the sun's shafts and shadows differ", (), ("allowsunshine off",), 12, ("allowsunshine on",)),
    ("way of drawing", "light and shadows differ", (), ("forcerenderingpath VERTEXLIT",), 12, ("forcerenderingpath USEPLAYERSETTINGS",)),
    ("ground's detail", "hills far off are coarser", (), ("terrainpixelerror 200",), 12, ("terrainpixelerror 5",)),
    ("clock", "night", (), ("lightingtimeofdayoverride night",), 8, ("lightingtimeofdayoverride off",)),
    ("lamp", "a light round him in the night", ("lightingtimeofdayoverride night",), ("cavelight on",), 6, ("cavelight off", "lightingtimeofdayoverride off")),
    ("rain", "heavy rain", (), ("forcerain heavy",), 70, ("forcerain sunny",)),
    ("numbers", "the frame rate on the screen", (), ("togglefpsdisplay",), 6, ("togglefpsdisplay",)),
    ("body", "his body's outline", (), ("capsulemode on",), 6, ("capsulemode off",)),
    ("things", "sticks before him", (), ("spawnpickup 57", "spawnitem 57"), 6, ()),
    ("blueprint", "a fire's blueprint before him", (), ("selectblueprint Fire",), 6, ("cancelallghosts",)),
    ("animal", "a deer", (), ("spawnanimal deer",), 6, ("killallanimals",)),
    ("enemy", "an armsy", (), ("spawnmutant armsy",), 8, ("killclosestenemy",)),
    ("grass", "the grass round him is cut", (), ("cutgrass 20",), 8, ()),
    ("trees", "trees fall or lie", (), ("cutdowntrees 50",), 15, ()),
    ("harm", "he is hit and poisoned", (), ("fakehitplayer", "poison"), 5, ()),
)
KILLS = ("killlocalplayer", "killmefast")   # after everything else


def line(r):
    return r.shared("line")


def lib(r):
    return r.shared("replays")


def day(r):
    return float(r.g.get(DAY, "Instance.TimeOfDay") or "nan")


def light(r):
    """Whether the lamp of `cavelight` hangs on him."""
    said = "\n".join(r.g.run('call static:TheForest.Utils.LocalPlayer Transform.Find "CaveLight"')[0].lines)
    return "" if "returned" not in said else "no" if "returned null" in said or re.search(r"returned\s*$", said) else "yes"


# --- each command once (9) -------------------------------------------------------------------------------


def offered(r):
    """The game's commands the tool offers now, read from its own list."""
    have = {t for t, _ in line(r).listed(r, "help ")}
    return [c["command"] for c in table() if c["command"] in have and c["command"] not in OURS + ("help",)]   # `help` is ours alone


def table():
    with open(TABLE, encoding="utf-8", newline="") as f:
        return list(csv.DictReader(f, delimiter="\t"))


def lines_of(names):
    """What is typed for each: a switch both ways, else one sensible word."""
    out = []
    for c in table():
        n, words = c["command"], [w for w in c["words"].split() if w != "toggle"]
        if n not in names:
            continue
        if n in WORDS or c["arg_used"] != "yes" or c["param"] == "Transform":   # those four take nothing here
            out.append(" ".join((n, WORDS.get(n, ""))).strip())
        elif set(words) == {"on", "off"}:
            out += [n + " off", n + " on"] if c["words"].split()[-1] == "on" else [n + " on", n + " off"]
        elif words and "<" not in c["words"]:
            out.append("%s %s" % (n, words[0]))
        else:
            out.append("%s %s" % (n, MADE_UP))
    return out


def ground(r):
    """GROUND's values now; one that can't be read says why."""
    return [e2e.parse_value(b.lines[0]) if b.lines and not b.error else "not read: %s" % b.error for b in r.g.run(*["get %s %s" % x for x in GROUND], errors_ok=True)]


def play(r, texts, watch=None):
    """The lines run one after another as from the typed line: [(line, done, what it answered, threw)]. `watch`: a list that
    gets (line, GROUND's values after it), and a picture is taken after each part."""
    l, out = line(r), []
    for start in range(0, len(texts), BATCH):
        part, mark = texts[start:start + BATCH], r.log.mark()
        if watch is None:
            r.g.run(*[x for t in part for x in ('call %s "%s" true' % (l.path(r, "Execute"), t), "wait 0.4")], timeout=300)
        else:
            for t in part:
                r.g.run('call %s "%s" true' % (l.path(r, "Execute"), t), "wait 0.4", timeout=300)
                watch.append((t, ground(r)))
            r.shot("part-%02d" % (start // BATCH + 1))
        said = r.said(mark)
        for t in part:
            m = re.search(r"Command line: (ran|not done:) %s( \([^\r\n]*\))?\s*(?:\r|\n|$)" % re.escape(t), said)
            threw = "Game console: %s threw" % t.split(" ")[0] in said
            out.append((t, m.group(1) == "ran" if m else None, (m.group(2) or "").strip(" ()") if m else "", threw))
        if not e2e.in_game(r.g):
            r.stop("the save is gone after one of: " + ", ".join(part))
    return out


def registry(r):
    """Keeps the game's own settings; gives back what writes them back (scripts/unity_prefs.py)."""
    if os.name != "nt":
        return lambda: None
    path = "Software\\%s\\%s" % tuple(r.g.get("static:UnityEngine.Application", n).strip('"') for n in ("companyName", "productName"))
    try:
        back, said = unity_prefs.keep(path)
    except OSError as e:
        return r.stop("the game's settings in the registry could not be kept (%s): its commands may change them, so none is played" % e)
    if said:
        print(said, flush=True)
    return back


def thrown_away(r, body):
    """body(the offered names), then the game is closed and started again whatever happened, its own settings and files as before."""
    lib(r).calm(r)
    names = offered(r)
    if len(names) < 100:
        r.stop("only %d of the game's commands are offered" % len(names))
    back = registry(r)
    beside = lambda: set(os.listdir(str(e2e.GAME_ROOT))) if e2e.GAME_ROOT.exists() else set()
    before = beside()

    def clean():
        back()
        for n in beside() - before:
            if re.match(r"(?i)(inspectgo|diag|renderers|lobby|profil).*\.(txt|csv|log)$", n):
                (e2e.GAME_ROOT / n).unlink()
    try:
        body(names)
    finally:
        try:
            r.restart_game(clean)
        finally:
            if unity_prefs.KEPT.exists():
                print("The game's settings are NOT back yet: %s. With the game closed, play this step again: it puts them back." % unity_prefs.KEPT, flush=True)
                r.by_hand("THE GAME'S OWN SETTINGS ARE NOT BACK YET (%s): close the game and play this step again, it ends by writing them back" % unity_prefs.KEPT.name)
    e2e.load_slot(r.context(), e2e.SLOT)


def every(r):
    """Step 9: each command once, does it answer; which of them take the ground away."""
    def body(names):
        watch, first = [], ground(r)
        done = play(r, [t for t in lines_of(names) if t.split(" ")[0] not in NEVER + ENDING + LAST], watch)
        r.cheats(GodMode=True)
        done += play(r, [t for t in lines_of(names) if t.split(" ")[0] in LAST and "kill" not in t])
        (r.folder / "commands.txt").write_text("\n".join("%-45s %-8s %s" % (t, "threw" if x else "?" if d is None else "done" if d else "not done", a) for t, d, a, x in done) + "\n", encoding="utf-8")
        r.read("%d lines of %d of the game's commands: those with no answer in the log" % (len(done), len(names)), "none", [t for t, d, _, _ in done if d is None], lambda v: v == [] and len(done) > 100)
        r.read("those that threw", "none, or one the game itself can't do", [t for t, _, _, x in done if x], lambda v: v == [] and len(done) > 100)
        refused = [(t, a) for t, d, a, x in done if d is False and not x]
        r.read("those the typed line itself refused: a wrong word in this script", "none", [t for t, a in refused if a.startswith("COMMAND NOT RUN")] if done else "", lambda v: v == [] and len(done) > 100)
        r.read("those NOT DONE that give no reason", "none", [t for t, a in refused if ", " not in a] if done else "", lambda v: v == [] and len(done) > 100)
        changed = [(t, v) for (t, v), was in zip(watch, [first] + [v for _, v in watch]) if v != was]
        for t, v in changed:
            print("the ground (drawn, on, the camera's layers) after `%s`: %s" % (t, v))
        r.read("the lines after which the ground is drawn otherwise than before", "terrainrender off, terrainrender on",
               [t for (t, v), was in zip(watch, [first] + [v for _, v in watch]) if v[:2] != was[:2]] if first[:2] == ["True", "True"] else None, lambda v: v == ["terrainrender off", "terrainrender on"])
        parts = [(watch[k][0], watch[min(k + BATCH, len(watch)) - 1][0]) for k in range(0, len(watch), BATCH)]
        for k in range(0, len(parts), 4):
            r.look("is the ground there: after the lines from " + "; from ".join("`%s` to `%s`" % p for p in parts[k:k + 4]), *["part-%02d" % (n + 1) for n in range(k, min(k + 4, len(parts)))])
        print("%d lines were NOT DONE, each with its reason in commands.txt" % len(refused))
    thrown_away(r, body)
    r.by_hand("`killendboss` and `setexitedendgame` are left out, they may count as the ending on Steam")


def kinds(r):
    """Step 9p: one command of each kind by its picture, a few by their number, the two that kill him last."""
    def body(names):
        l, f = line(r), lib(r).first(r)

        def stand():
            r.g.run("release all", "tp %.2f %.2f %.2f 270" % (f.X, f.Y, f.Z), "wait 1")
        play(r, ["time noon"])
        for i, (kind, seen, setup, texts, wait, undo) in enumerate(KINDS):
            missing = [t for t in setup + texts + undo if t.split(" ")[0] not in names]
            if missing:
                r.read("%s: offered" % kind, ", ".join(texts), "not offered: " + ", ".join(missing), lambda v: False)
                continue
            shots = ["kind-%02d-%s" % (i, n) for n in ("before", "2s", "late", "back")]
            if kind == "enemy":
                r.cheats(NoEnemies=False)
            if kind == "harm":   # the last of them: from here on he can be hurt (god mode writes his health back every frame)
                r.cheats(GodMode=False)
            stand()
            play(r, list(setup))
            r.g.run("wait 1.5")
            r.shot(shots[0])
            done = play(r, list(texts))
            r.g.run("wait 1.6")
            r.shot(shots[1])
            off = ground(r)
            r.g.run("wait %d" % (wait - 2), timeout=120)
            r.shot(shots[2])
            play(r, list(undo))
            r.g.run("wait %d" % (12 if kind == "rain" else 3))
            r.shot(shots[3])
            if kind == "enemy":
                r.cheats(NoEnemies=True)
            r.read("`%s`: answered done" % "`, `".join(texts), "yes, each", [d for _, d, _, _ in done], lambda v: v == [True] * len(texts))
            if kind == "ground":
                r.read("`terrainrender off`, then `on`: is the ground drawn, by the game's own value", "False, True", [off[0], ground(r)[0]], lambda v: v == ["False", "True"])
            r.look("`%s`: %s. Before, after 2 s, after %d s, %s" % ("`, `".join(texts), seen, wait, "then `%s`" % "`, `".join(undo) if undo else "3 s later"), *shots)
        r.cheats(GodMode=False)
        numbers(r)
        for i, name in enumerate(KILLS):
            if i:   # the first may have left him anywhere: the save once more
                e2e.to_title(r.context())
                e2e.load_slot(r.context(), e2e.SLOT)
                r.cheats(GodMode=False, NoEnemies=True)
            stand()
            shots = ["%s-%s" % (name, n) for n in ("before", "2s", "10s")]
            r.shot(shots[0])
            mark = r.log.mark()
            r.g.run('call %s "%s" true' % (l.path(r, "Execute"), name), "wait 2")
            r.shot(shots[1])
            r.g.run("wait 8")
            r.shot(shots[2])
            r.read("`%s`: the log" % name, "ran", " ".join(re.findall(r"Command line: ([^\r\n]*%s[^\r\n]*)" % name, r.said(mark))), lambda v: v.startswith("ran"))
            r.look("`%s`: he dies. Before, after 2 s, after 10 s" % name, *shots)
    thrown_away(r, body)


def numbers(r):
    """Those that show best as a number: each said, then read from the game."""
    def after(text, target, path):
        play(r, [text])
        return float(r.g.get(target, path) or "nan")
    time, me = "static:UnityEngine.Time", "static:TheForest.Utils.LocalPlayer"
    r.read("`timescale 2`, `timescale 1`: the game's speed", "2, 1", [after("timescale 2", time, "timeScale"), after("timescale 1", time, "timeScale")], lambda v: v == [2, 1])
    r.read("`setcurrentday 5`, `setcurrentday 7`: the day", "5, 7", [after("setcurrentday 5", "static:Clock", "Day"), after("setcurrentday 7", "static:Clock", "Day")], lambda v: v == [5, 7])
    r.read("`setstat Health 20`, `setstat full`: his health", "about 20, over 90", [after("setstat Health 20", "player", "PlayerStats.Health"), after("setstat full", "player", "PlayerStats.Health")], lambda v: 10 <= v[0] <= 30 and v[1] > 90)

    def sticks():
        m = re.search(r"(-?\d+)\s*$", "".join(r.g.run("call %s Inventory.AmountOf 57 true" % me)[0].lines))
        return int(m.group(1)) if m else None
    held = [sticks()]
    for text in ("removeitem 57", "additem 57", "removeitem 57"):
        play(r, [text])
        held.append(sticks())
    r.read("sticks in the bag: at first, after `removeitem 57`, `additem 57`, `removeitem 57`", "the third more than the second, the last less than the third", None if None in held else held, lambda v: v[2] > v[1] and v[3] < v[2])


def quiet(r):
    """Step 9n: those whose doing no picture showed on 30 December (rain, ground's detail, trees, poison), read as numbers, and the armsy taken away again."""
    def body(names):
        need = ("forcerain", "terrainpixelerror", "cutdowntrees", "poison", "spawnmutant", "killclosestenemy")
        gone = [n for n in need if n not in names]
        if gone:
            return r.read("offered: " + ", ".join(need), "all", "not offered: " + ", ".join(gone), lambda v: False)
        f, sky, land = lib(r).first(r), "static:TheForest.Utils.Scene", "static:UnityEngine.Terrain"
        r.g.run("release all", "tp %.2f %.2f %.2f 270" % (f.X, f.Y, f.Z), "wait 1")
        play(r, ["time noon"])
        fine = lambda: float(r.g.get(land, "activeTerrain.heightmapPixelError") or "nan")
        v = [fine()]
        for text in ("terrainpixelerror 200", "terrainpixelerror 5"):
            play(r, [text])
            v.append(fine())
        r.read("`terrainpixelerror 200`, then `5`: the ground's own value before, after each", "another one, 200, 5", v, lambda v: v[0] == v[0] and v[0] != 200 and v[1:] == [200, 5])
        # It counts by the game's own list of trees; how many it said stand cut, before and after.
        def cut():
            said = play(r, ["cutdowntrees count"])[0][2]
            print("`cutdowntrees count` answered:", said)
            m = re.search(r"\d+", said)
            return int(m.group(0)) if m else None
        v = [cut()]
        play(r, ["cutdowntrees 50"])
        r.g.run("wait 8")
        v.append(cut())
        print("trees cut, by `cutdowntrees count` before and after `cutdowntrees 50`:", v)
        r.read("`cutdowntrees 50`: trees cut by the game's own count, before and after", "50 more", None if None in v else v, lambda v: 45 <= v[1] - v[0] <= 55)
        weather = lambda: [r.g.get(sky, "WeatherSystem." + n) for n in ("State", "CurrentType")]
        was = weather()
        play(r, ["forcerain heavy"])
        start, now = time.time(), weather()
        while now[0] != "Raining" and time.time() - start < 120:   # the clouds grow first, some 40 s (game-notes, Weather)
            r.g.run("wait 4")
            now = weather()
        r.read("`forcerain heavy`: the weather before; within 2 minutes (it took %d s)" % (time.time() - start), "not Raining; Raining, Heavy", [was, now], lambda v: v[0][0] != "Raining" and v[1] == ["Raining", "Heavy"])
        r.look("`forcerain heavy`: thin streaks of rain, the light darker", r.shot("rain"))
        play(r, ["forcerain sunny"])
        r.cheats(NoEnemies=False)
        r.g.run("wait 1")
        enemies = lambda: {h for h, _ in r.shared("side_by_side").nearest(r, "EnemyHealth", 40)}
        before = enemies()
        play(r, ["spawnmutant armsy"])
        r.g.run("wait 3")
        came = enemies() - before
        done = play(r, ["killclosestenemy"])
        r.read("`spawnmutant armsy`: enemies more within 40 m; then `killclosestenemy`: answered done", "1 or more, yes", [len(came), done[0][1]], lambda v: v[0] >= 1 and v[1] is True)
        r.cheats(GodMode=False, NoEnemies=True)
        r.g.run("wait 5")
        play(r, ["setstat full"])
        health = lambda: float(r.g.get("player", "PlayerStats.Health") or "nan")
        v = [health()]
        r.g.run("wait 15")
        v.append(health())
        play(r, ["poison"])
        r.g.run("wait 15")
        v.append(health())
        r.read("his health at first, after 15 s, and 15 s after `poison`", "the first two alike, the last less", v, lambda v: abs(v[0] - v[1]) < 0.5 and v[2] < v[1] - 0.5)
    thrown_away(r, body)


# --- the rest --------------------------------------------------------------------------------------------


def own_names(r):
    """8: ours keep a shared name, the game's comes with `game`."""
    l, x = line(r), lib(r)
    f, y = r.load("08_first_move"), lib(r).calm(r)
    names = [t for t, _ in l.listed(r, "game ")]
    r.read("`game `: the commands that share a name with ours", "goto, perhaps enemies", names, lambda v: "goto" in v and set(v) <= {"goto", "enemies"})
    a = (f.X + 12, y + 1, f.Z)
    said = l.do(r, "game goto %.0f %.0f %.0f" % a, wait=1.5)
    r.read("`game goto` with three numbers: metres from there", "under 2", round(x.flat(x.here(r), a), 1) if said else "", lambda v: v < 2)
    said = l.do(r, "game goto " + MADE_UP)
    r.read("`game goto` with a name that nothing has", "NOT DONE, the game's own reason", said, lambda v: "NOT DONE" in v and "not found" in v)
    said = l.do(r, "goto %.0f %.0f %.0f" % (f.X, y + 1, f.Z), wait=1.5)
    r.read("`goto` with three numbers is still ours", "MOVED TO", said, lambda v: v.startswith("MOVED TO"))


def wipes(r):
    """10: what wipes something asks twice and never runs from a key. ENTER is pressed once, then ESC."""
    l = line(r)
    lib(r).calm(r)
    for text, why in (("clearsaveslot sp 1", "Empties save slots"), ("save", "Overwrites the save"), ("clearallsettings", "Resets every game setting")):
        l.open_line(r)
        l.put(r, text)
        r.g.run("call %s true" % l.path(r, "Enter"), "wait 0.4")
        s = l.state(r)
        if text.startswith("clearsave"):
            r.look("`clearsaveslot sp 1`, ENTER once: a red line, ENTER again", r.shot("wipe"))
        r.g.run("call %s" % l.path(r, "_s.Escape"), "wait 0.2")
        r.read("`%s`, ENTER once, then ESC: what it said, the text left" % text, "%s, ENTER again; empty" % why, [s["hint"], s["right"], l.get(r, "_s.Edit.Text")], lambda v, why=why: v == [why, "ENTER again", l.NOTHING])
        l.close(r)
    mark = r.log.mark()
    r.g.run('call %s "save" false' % l.path(r, "Execute"), "wait 0.5")
    r.read("`save` as from a key: the log", "not done, save runs from the command line only", " ".join(re.findall(r"Command line: ([^\r\n]*save[^\r\n]*)", r.said(mark))), lambda v: v.startswith("not done") and "command line only" in v)


def by_key(r):
    """10's last line: `save` on a key, pressed for real."""
    l = line(r)
    lib(r).calm(r)
    keys = r.shared("20_typed_line").SCAN   # F8 itself sends a run from the Finish screen, so `bind` refuses it
    key = next((t.upper() for t, _ in l.listed(r, "bind ") if t.upper() in keys), None)
    if key is None:
        return r.stop("no free key for this")
    r.undo('call %s "unbind %s" true' % (l.path(r, "Execute"), key.lower()), "wait 0.3")
    said = l.do(r, "bind %s save" % key.lower())
    r.read("`bind %s save`" % key.lower(), key + " BOUND, save", said, lambda v: v == key + " BOUND, save")
    mark = r.log.mark()
    r.real("key", 0, keys[key], 0.05)
    r.g.run("wait 0.4")
    r.look(key + " pressed: why nothing was saved, on the screen", r.shot("key-save"))
    r.read(key + " pressed: the log", "not done, save runs from the command line only", " ".join(re.findall(r"Command line: ([^\r\n]*save[^\r\n]*)", r.said(mark))),
           lambda v: v.startswith("not done") and "command line only" in v)


def run_file(r):
    """14: the run file knows none of the game's commands and never looks for them."""
    l = line(r)
    names = [c["command"] for c in table() if c["command"] not in OURS + ("help", "save")]
    have = [t for t, _ in l.listed(r, "help ")]
    r.read("`help `'s names in the run file: how many, the game's commands there", "some, none", [len(have), [n for n in names if n in have]], lambda v: v[0] > 5 and v[1] == [])
    few = ("cavelight", "setstat", "heal", "give", "speed", "spawn", "game")
    runs = {n: l.shows(r, n + " on")["runs"] for n in few}
    r.read("%s typed: may each run" % ", ".join(few), "none", [n for n in few if runs[n] == "True"] if set(runs.values()) <= {"True", "False"} else None, lambda v: v == [])
    said = r.said(0)
    r.read("`Game console:` lines in the whole log", "0", said.count("Game console:") if "ForestOverlay" in said else None, lambda v: v == 0)


def at_title(r):
    """13's first line. Not right after a start: the line opened while the game's commands are still read knows none of them."""
    e2e.to_title(r.context())
    r.until("the game's commands read", lambda: "commands offered" in r.said(0), 60)
    r.read("at the title: `heal`", "STATS NOT FILLED, load a game first", line(r).do(r, "heal"), lambda v: v.startswith("STATS NOT FILLED") and "load a game first" in v)
    e2e.load_slot(r.context(), e2e.SLOT)


def wrong(r):
    """11 and 12."""
    l = line(r)
    lib(r).calm(r)
    s = l.shows(r, "godmode maybe")
    r.read("`godmode maybe`: may it run, why", "False, toggle or off or on", [s["runs"], s["hint"]], lambda v: v[0] == "False" and "off" in v[1])
    said = l.do(r, "setwindintensity x")
    r.read("`setwindintensity x`", "NOT DONE, a reason in plain words", said, lambda v: "NOT DONE" in v and "Exception" not in v and "," in v)
    mark = r.log.mark()
    said = l.do(r, "listitems", wait=1.5)
    # one entry of the log may hold many lines: all up to the next entry count
    told = [t for e in re.findall(r"(?ms)Game console: listitems: (.*?)(?=^\[\w+ *:|\Z)", r.said(mark)) for t in e.splitlines() if t.strip()]
    items = re.findall(r"\S \[\d+\]", " ".join(told))   # the game writes them all on one line
    print("listitems:", len(items), "items in", len(told), "lines, the first:", told[:2])
    r.read("`listitems`: what it answers, items in the log", "its first line, over 50", [said[:60], len(items)], lambda v: v[0].upper().startswith("GAME LISTITEMS") and v[1] > 50)


def off(r):
    """13: GAME unticked in OVERLAY FEATURES."""
    l = line(r)
    lib(r).calm(r)
    r.undo('call %s "set feature game on" true' % l.path(r, "Execute"), "wait 0.5")
    l.do(r, "cavelight on")
    on = light(r)
    l.do(r, "set feature game off")
    r.g.run("wait 0.5")
    r.read("`cavelight on`, then the feature GAME off: is the lamp there before, after; the game's commands offered", "yes, no, none", [on, light(r), len(offered(r))], lambda v: v == ["yes", "no", 0])
    l.do(r, "set feature game on")
    r.read("GAME on again: the game's commands offered", "over 100", len(offered(r)), lambda v: v > 100)


def loads(r):
    """15: a Quick load and a Full load after them."""
    l, c, p = line(r), r.shared("05_clock_start"), r.shared("09_put_back")
    f, y = r.load("08_first_move"), lib(r).calm(r)
    r.undo("set static:UnityEngine.Time timeScale 1")
    l.do(r, "time noon")
    r.g.run("wait 1")
    sid = "e2e-r22-loads"
    c.make_state(r, sid, (f.X, y, f.Z))
    for full in (False, True):
        l.do(r, "cavelight on")
        l.do(r, "time night")
        l.do(r, "speed 2")
        changed = [light(r), round(day(r)), float(r.g.get("static:UnityEngine.Time", "timeScale"))]
        p.go(r, sid, load=full)
        r.until("the end of the load", lambda: r.g.status().get("savestates") == "idle", 90)
        if f.holding(r.g):   # the wait for the first move stands at speed 0: read after it
            f.move(r.g)
        r.g.run("wait 1")
        now = [light(r), round(day(r)), float(r.g.get("static:UnityEngine.Time", "timeScale"))]
        r.read("`cavelight on`, `time night`, `speed 2`, then a %s: lamp, clock (0 noon, 150 night), speed before and after" % ("Full load" if full else "Quick load"),
               "yes, 150, 2; no, about 0, 1", [changed, now], lambda v: v[0][0] == "yes" and abs(v[0][1] - 150) < 3 and v[0][2] == 2 and v[1][0] == "no" and (v[1][1] < 12 or v[1][1] > 355) and v[1][2] == 1)


LEFT = {"T-1443": "9 and 9p passed on 30 December but for what 9n reads: 9n whole closes it. 9p shows one command of each kind; the rest of a kind, and those with nothing to see (coop, profiler, logs), are taken by their answer in step 9 alone"}

STEPS = [
    ("14", "the run file has none of it", ["T-1443"], run_file, True),
    ("8", "game goto and ours", ["T-1443"], own_names, False),
    ("10", "commands that wipe something", ["T-1443"], wipes, False),
    ("10k", "save on a key, pressed", ["T-1443"], by_key, True),
    ("11", "wrong words, a long answer", ["T-1443"], wrong, False),
    ("13t", "heal at the title", ["T-1443"], at_title, True),
    ("13", "GAME switched off", ["T-1443"], off, False),
    ("15", "loads after light, clock and speed", ["T-1443"], loads, False),
    ("9", "every offered command once", ["T-1443"], every, True),   # alone: a second game shares the registry
    ("9p", "one command of each kind by its picture", ["T-1443"], kinds, True),   # the same
    ("9n", "what no picture shows, as numbers", ["T-1443"], quiet, True),   # the same
]
