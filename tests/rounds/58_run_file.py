"""Round 58 of the test plan's scripts: the run file alone (its pages, its typed line, a first start with no config), then
with the practice file each control of the settings pages clicked by the real mouse. On a website of the round's own; the
config and the overlay's folder come back whole. Played by scripts/play-round.py."""
import re

import e2e
import round_site

NAME = "The run file alone, each control clicked"
FILES = "run"
PRACTICE = ("4k", "5k", "6k")
SITE = {}
LARGE = (2560, 1440)
NOT_CLICKED = ("site.delete",)
SEEN = "ShowSpeed"     # a value of the HUD, off in a new install, on screen as soon as it is on
VERSION = re.compile(r"v?\d+\.\d+\.\d+\S*$", re.I)


def pages(r):
    return r.shared("pages")


def lib(r):
    return r.shared("controls")


def edit(r):
    return r.shared("edit_hud")


def in_save(r):
    if not e2e.in_game(r.g):
        e2e.load_slot(r.context(), e2e.SLOT)


def own_pages(r):
    """T-0759, T-0748, T-0960: DEATHS and GENERAL with the run file alone, beside their mocks."""
    in_save(r)
    m = pages(r)
    m.beside(r, "deaths-run", ["ON DEATH"], (m.BIG, m.NARROW))
    m.beside(r, "settings-general", ["RUNNER"], (m.BIG, m.NARROW))
    m.beside(r, "settings-keys-run", ["RUNS"], (m.BIG, m.NARROW))
    shown = [t for t in lib(r).declared(r) if t.startswith(("game.", "paint.", "views.", "hints."))]
    r.read("settings of the practice file that show with the run file alone", "none", shown, lambda v: v == [])


def typed(r):
    """T-2196.md 1, 2, 5: `hud` and `rebind` with the run file."""
    in_save(r)
    r.shared("21_typed_menu").hud(r, in_save)     # round 21's own way in needs the practice file
    l, t = r.shared("line"), r.shared("20_typed_line")
    r.undo('call %s "rebind abort run default" true' % l.path(r, "Execute"))
    before = [i for n, i in l.listed(r, "rebind ") if n == "abort run"]
    key = t.free_key(r)
    said = l.do(r, "rebind abort run " + key)
    r.read("`rebind abort run %s`" % key, "ABORT RUN, > %s" % key, said, lambda v: v.startswith("ABORT RUN") and ("> " + key.upper()) in v.upper())
    said = l.do(r, "rebind abort run none")
    r.read("`rebind abort run none`", "NO KEY", said, lambda v: "NO KEY" in v.upper())
    said = l.do(r, "rebind abort run mouse 0")
    r.read("`rebind abort run mouse 0`: the answer, the key it has", "refused, none still", [said, [i for n, i in l.listed(r, "rebind ") if n == "abort run"]],
           lambda v: v[0] != "" and ">" not in v[0] and len(v[1]) == 1 and "mouse" not in v[1][0].lower())
    l.do(r, "rebind abort run default")
    r.read("`rebind abort run default`: its key as before", str(before), [i for n, i in l.listed(r, "rebind ") if n == "abort run"] if before else None, lambda v: v == before)


def typed_restart(r):
    """T-2196.md 7."""
    in_save(r)
    r.shared("21_typed_menu").restart(r, in_save)


def others(m, texts):
    """The texts that are neither the round's notice nor the title line."""
    return [t for t in texts if "ROUND 58 MEASURES" not in m.M.words(t) and m.M.words(t) not in ("FOREST OVERLAY", "PRACTICE") and not VERSION.match(t.strip())]


def first_start(r):
    """T-0739, T-1652: a start with no config of the runner's and no HUD profile: only what keeps the round apart stays (the
    round's site, no account, the bridge, no check for updates), so nothing of a live install is asked or brought back.
    The launcher's Play! starts the game in a size of its own (docs/game-notes.md), so there is one such start; at each
    size the screen the HUD was made for is unset (0, as in a new config) and the next frame records it anew."""
    m, h = pages(r), edit(r)
    if not e2e.CFG.exists():
        return r.stop("there is no config file")
    keep = dict(round_site.GAME_CONFIG)
    keep.update({("Diagnostics", "TestBridge"): "true", ("Network", "CheckAtStartup"): "false", ("Site", "Url"): r.site.url, ("General", "FreshSlate"): "1"})     # else it is an old look's config: reset, NEW LOOK

    def fresh():
        e2e.CFG.write_text(round_site.with_values("", keep), encoding="utf-8")
        e2e.remove(list((e2e.CONFIG / "hud").glob("*")))
    if e2e.in_game(r.g):
        e2e.to_title(r.context())
    r.restart_game(fresh)
    # The bridge needs a config, so the overlay takes this for an install that was there: told otherwise before the HUD asks
    new = "static:ForestOverlay.Core.PracticePack InstallExisted"
    r.undo("set %s true" % new)
    r.g.run("set %s false" % new)

    def at(size):
        r.window(*size)
        ui = h.path(r, h.HUD + "._settings.Ui.")
        r.g.run("set %sRefW 0" % ui, "set %sRefH 0" % ui, "wait 0.5")
        if h.get(r, h.HUD + "._settings.Ui.RefW") in ("", "0"):
            r.stop("no screen was recorded for the HUD at %dx%d" % size)
    sizes = (m.BIG, m.WIDE, LARGE)
    for size in sizes:
        r.window(*size)     # no HUD piece is drawn at the title, so none records the screen there
        r.look("a first start at %dx%d, the title: the title line, one line on the key that opens the menu, nothing else of the overlay" % size, r.shot("first-%d-title" % size[0]))
    e2e.load_slot(r.context(), e2e.SLOT)
    r.g.run("tab close", "wait 8")   # notices go
    scale = {}
    for size in sizes:
        at(size)
        tag = "first-%d" % size[0]
        r.shot(tag)
        r.g.run("notice 5 round 58 measures", "wait 0.3")   # a text it can read: with none on screen no frame is written
        frame = m.take(r, tag + "-measured", 1)
        texts = [t[0].text for t in frame.texts()]
        if not any("ROUND 58 MEASURES" in m.M.words(t) for t in texts):
            return r.stop("the notice the frame is known by was not read: %s" % texts[:3])
        extra = others(m, texts)
        # is a HUD text too many read this way at all? One switched on must be found
        h.shows(r, SEEN, True)
        r.g.run("notice 5 round 58 measures", "wait 0.4")
        more = others(m, [t[0].text for t in m.take(r, tag + "-with-one", 1).texts()])
        h.shows(r, SEEN, False)
        if len(more) <= len(extra):
            return r.stop("a HUD line switched on is not in the measured frame either, so nothing can be said about texts beside the title line")
        r.read("the HUD of a first start in play at %dx%d: texts beside the title line" % size, "none", extra, lambda v: v == [])
        if size == m.BIG:
            m.with_mock(r, "hud-default", tag, frame, "the HUD of a first start in play")
        else:
            r.look("the HUD of a first start in play at %dx%d: the title line alone" % size, tag)
        ui = h.HUD + "._settings.Ui."
        scale[size] = [int(h.get(r, ui + "RefW") or 0), int(h.get(r, ui + "RefH") or 0), round(float(h.get(r, ui + "F") or 0), 2)]
        r.g.run("wait 6")            # that notice goes
    r.read("the screen the HUD of a first start is made for (1080 high in this one's shape), its scale, at 1920x1080, 1366x768, 2560x1440", "1920x1080, 1; 1921x1080, 0.71; 1920x1080, 1.33", list(scale.values()), lambda v: v == [[1920, 1080, 1.0], [1921, 1080, 0.71], [1920, 1080, 1.33]])


def of(r, *starts):
    return {k: v for k, v in lib(r).declared(r).items() if k.startswith(starts) and v[0] not in ("Action", "Part") and k not in NOT_CLICKED}


# Rows of several controls (SettingKind.Part) and who clicks them; views.replay.values draws nothing (T-0886).
CLICKED = {"row.general.heldproblems": "round 44, step 4k", "edit.inputs.keys": "round 48's own step, played below", "views.replay.values": "draws nothing"}
ENTER, STICK, EIGHT = "1c", ("1f", "14", "17", "2e", "25"), "09"


def parts(r, name, done, *starts):
    """Says which rows of several controls the page has that nothing here clicks."""
    shown = lib(r).declared(r)
    left = sorted(k for k, v in shown.items() if k.startswith(starts) and v[0] == "Part" and k not in done and k not in CLICKED)
    r.read("%s: rows of several controls that no script clicks" % name, "none", left if any(k.startswith(starts) for k in shown) else None, lambda v: v == [])


def field(r, module, path):
    return lambda: r.g.get(e2e.PLUGIN, r.g.mod(module) + "." + path)


def on_death(r, scroll):
    c = lib(r)
    k = c.Clicks(r, "DEATHS", scroll)
    if k.row("On death: its list opens", field(r, "deaths", "_onDeathDd.IsOpen"), lambda f: c.mark(f, "On death")):
        k.field("On death: DEFAULT picked", "deaths", "_choiceCfg.Value", c.word("Default"))
    k.done()
    return ("deaths.ondeath.practice",)


def item_caps(r, scroll):
    """+ Item, 'stick' typed and Enter; a number typed; the cross."""
    c = lib(r)
    k, n = c.Clicks(r, "ITEM CAPS", scroll), field(r, "inventorytools", "_caps.Count")
    r.set("inventorytools", "_capsOnCfg.Value", "true")     # its rows are grey while it is off
    before = int(n() or 0)
    try:
        if k.row("+ Item: Stick added", n, lambda f: c.mark(f, "+ Item"), keys=STICK + (ENTER,), wait=0.8):
            item = r.g.get(e2e.PLUGIN, r.g.mod("inventorytools") + "._capLabels[%d].text" % before)
            r.g.run("call static:ForestOverlay.Core.MenuRows CancelTyping", "wait 0.3")     # its number is picked for typing
            k.row("%s: its number typed" % item, field(r, "inventorytools", "_capsCfg.Value"), c.beside(item), keys=(EIGHT, ENTER))

            def cross(frame):     # an icon, not in the measured frame: in the 24 units right of the number
                at = next((t[0].ink for t in frame.texts() if t[0].text.strip() == "8" and c.mark(frame, item) and abs(t[0].ink[1] + t[0].ink[3] / 2 - c.mark(frame, item)[1]) < 8), None)
                return (at[0] + at[2] + 18, at[1] + at[3] / 2) if at else None
            k.row("%s: its cross" % item, n, cross)
    finally:
        while int(n() or 0) > before:
            last = int(n())
            r.g.run("call %s %s.RemoveCap %d" % (e2e.PLUGIN, r.g.mod("inventorytools"), last - 1), "wait 0.3")
            if int(n() or 0) >= last:
                break
    k.done()
    return ("game.itemcaps.rows",)


def paint(r, scroll):
    c, m = lib(r), pages(r)
    k = c.Clicks(r, "PAINT", scroll)
    now = int(field(r, "paint", "_colourCfg.Value")() or 0)
    k.field("Colour: another swatch", "paint", "_colourCfg.Value", c.swatch("Colour", 8, (now + 3) % 8))
    for one in ("Paint", "Erase", "Undo"):
        m.typed(r, "open settings paint")
        k.row("%s: its key cap opens KEYS" % one, field(r, "settings", "_page"), c.beside(one))
    k.done()
    return ("paint.colour", "paint.keys")


def run_lines(r):
    c = lib(r)
    k = c.Clicks(r, "RUN LINES")
    k.field("Keep after fail", "practicerun", "_keepFailedCfg.Value", lambda f: c.mark(f, "Keep after fail"))
    r.set("practicerun", "_lineBySpeedCfg.Value", "false")
    k.field("Colour: BY SPEED", "practicerun", "_lineBySpeedCfg.Value", c.word("BY SPEED", "Colour"))
    r.set("practicerun", "_lineAheadOn.Value", "false")
    k.field("Next seconds only: its tick", "practicerun", "_lineAheadOn.Value", c.tick_of("Next seconds only"))
    r.set("practicerun", "_lineAheadOn.Value", "true")
    k.field("Next seconds only: its slider", "practicerun", "_lineAhead.Value", lambda f: c.target(f, "Slider", "", "Next seconds only", ""), wait=1.5)     # written a moment after
    r.set("practicerun", "_markFieldsCfg.Value", "off")
    marks = field(r, "practicerun", "_markFieldsCfg.Value")
    k.row("Checkpoints: DOTS", marks, c.word("DOTS", "Checkpoints"))
    if k.row("Checkpoints: LABELS", marks, c.word("LABELS", "Checkpoints")):
        for one in ("TIME", "DELTA", "SPEED"):
            k.field("Label shows: " + one, "practicerun", "_markFieldsCfg.Value", c.word(one, "Label shows"))
    k.row("Checkpoints: OFF", marks, c.word("OFF", "Checkpoints"))
    k.done()
    return ("views.thisrun.keepfail", "views.compared.colour", "views.compared.ahead", "views.compared.checkpoints")


def timer_rows(r):
    c = lib(r)
    k = c.Clicks(r, "Edit HUD timer")
    if r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + ".ReferenceKind") not in ("Best", "Last", "Runner"):
        r.stop("Compare to is not one the live delta works with: its tick is grey")
    k.field("Live delta", "runtimer", "_liveDeltaCfg.Value", lambda f: c.mark(f, "Live delta"))
    names = [r.g.get(e2e.PLUGIN, r.g.mod("runtimer") + "._orderLabels[%d].text" % i).strip() for i in (0, 1)]
    for what in ("off or on", "back"):
        k.row("under the clock, %s: %s" % (names[0], what), field(r, "runtimer", "_orderOn[0]"), lambda f: c.mark(f, names[0]))

    def below(frame):
        """The grip of the first row (three hairlines at its right end) to under the second row."""
        a, b = c.mark(frame, names[0]), c.mark(frame, names[1])
        grips = [f.ink for f in frame.rows if a and f.kind == "fill" and 8 <= f.ink[2] <= 30 and f.ink[3] <= 3 and f.ink[0] > a[0] and abs(f.ink[1] - a[1]) < 9]
        return (grips[0][0] + grips[0][2] / 2, a[1], grips[0][0] + grips[0][2] / 2, a[1] + 1.7 * (b[1] - a[1])) if b and len(grips) == 3 else None
    k.field("under the clock: %s dragged under %s" % tuple(names), "runtimer", "_clockOrderCfg.Value", below)
    for one, cfg in (("Ahead", "_aheadCfg"), ("Behind", "_behindCfg"), ("Best segment", "_goldCfg")):
        if k.row("%s: its colours open" % one, field(r, "runtimer", "_colourOpen"), lambda f, w=one: c.mark(f, w)):
            k.field("%s: another colour" % one, "runtimer", cfg + ".Value", c.swatch(one, 5, 3, under=True))
    k.done()
    return ("edit.timer.liveDelta", "edit.timer.order", "edit.timer.colours")


def inputs_rows(r):
    c = lib(r)
    k = c.Clicks(r, "Edit HUD inputs")
    k.field("Pressed colour", "inputs", "_colourCfg.Value", lambda f: c.mark(f, "Pressed colour"))
    k.done()
    return ("edit.inputs.colour",)


ROWS = {"DEATHS": on_death, "GAME": item_caps, "PAINT": paint}


def settings(r, names, practice=True):
    in_save(r)
    m = pages(r)
    r.window(*m.BIG)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    scroll = r.g.mod("settings") + "._frame.S"
    for name, starts in names:
        if name == "DEATHS":
            r.set("deaths", "_choiceCfg.Value", "ReloadSave")   # its rows are grey at DEFAULT
        m.typed(r, "open settings " + name.lower())
        r.g.run("wait 1")
        lib(r).click_all(r, name, of(r, *starts), scroll)
        done = ROWS[name](r, scroll) if practice and name in ROWS else ()
        if done:
            m.typed(r, "open settings " + name.lower())
        parts(r, name, done, *starts)


GENERAL = ("site.", "net.", "perf.", "hints.", "row.general.")     # row.general.runs, row.general.perf: what is sent


def run_controls(r):
    settings(r, (("GENERAL", GENERAL), ("DEATHS", ("deaths.",))), practice=False)


def both_controls(r):
    settings(r, (("GENERAL", GENERAL + ("features.",)), ("DEATHS", ("deaths.",)), ("GAME", ("game.",)), ("PAINT", ("paint.",))))


def views(r):
    in_save(r)
    m, v = pages(r), r.shared("18_views")
    r.window(*m.BIG)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    v.page(r, v.LINES)
    lib(r).click_all(r, "RUN LINES", of(r, "views.lines.", "views.thisrun.", "views.compared."))
    done = run_lines(r)
    parts(r, "RUN LINES", done, "views.lines.", "views.thisrun.", "views.compared.")
    v.page(r, v.REPLAY)
    lib(r).click_all(r, "REPLAY", of(r, "views.replay."))
    parts(r, "REPLAY", (), "views.replay.")


def edit_hud(r):
    in_save(r)
    m, h = pages(r), edit(r)
    r.window(*m.BIG)
    for page, starts, rows in (("timer", "edit.timer.", timer_rows), ("finish", "edit.results.", None), ("inputs", "edit.inputs.", inputs_rows)):
        h.to(r, page)
        lib(r).click_all(r, "Edit HUD " + page, of(r, starts))
        parts(r, "Edit HUD " + page, rows(r) if rows else (), starts)
    h.close(r)
    r.shared("48_hud_pieces").key_clicks(r)     # the row of the keys: x, DEFAULT KEYS, ADD KEY


LEFT = {"T-0759": "a death with each answer (round 4, steps 4 and 4p)", "T-0957": "the Practice edit rows (round 16, step 2k)", "T-0748": "the held reports' row (round 44, step 4k)", "T-0955": "the held reports' row (round 44, step 4k)"}

STEPS = [
    ("1", "DEATHS, GENERAL, KEYS with the run file alone", ["T-0759", "T-0748", "T-0960"], own_pages, False),
    ("2", "`hud` and `rebind` with the run file", ["T-2196"], typed, False),
    ("2r", "a typed key and value over a restart", ["T-2196"], typed_restart, False),
    ("3", "a first start with no config at three sizes", ["T-0739", "T-1652"], first_start, False),
    ("1k", "GENERAL and DEATHS clicked, the run file alone", ["T-0748", "T-0759"], run_controls, True),
    ("4k", "Settings' pages clicked", ["T-0748", "T-0759", "T-0781", "T-0955"], both_controls, True),
    ("5k", "Views' pages clicked", ["T-0955"], views, True),
    ("6k", "Edit HUD's pages clicked", ["T-0957"], edit_hud, True),
]
