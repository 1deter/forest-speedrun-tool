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
        extra = [t for t in texts if "ROUND 58 MEASURES" not in m.M.words(t) and m.M.words(t) not in ("FOREST OVERLAY", "PRACTICE") and not VERSION.match(t.strip())]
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


def parts(r, name, *starts):
    """The rows of the page that hold more than one control: no script clicks them."""
    some = sorted(k for k, v in lib(r).declared(r).items() if k.startswith(starts) and v[0] == "Part")
    if some:
        r.by_hand("%s, not clicked here: %s: each control of these rows changes what it says, and back" % (name, ", ".join(some)))


def settings(r, names):
    in_save(r)
    m = pages(r)
    r.window(*m.BIG)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    for name, starts in names:
        if name == "DEATHS":
            r.set("deaths", "_choiceCfg.Value", "ReloadSave")   # its rows are grey at DEFAULT
        m.typed(r, "open settings " + name.lower())
        r.g.run("wait 1")
        lib(r).click_all(r, name, of(r, *starts), r.g.mod("settings") + "._frame.S")
        parts(r, name, *starts)


GENERAL = ("site.", "net.", "perf.", "hints.", "row.general.")     # row.general.runs, row.general.perf: what is sent


def run_controls(r):
    settings(r, (("GENERAL", GENERAL), ("DEATHS", ("deaths.",))))


def both_controls(r):
    settings(r, (("GENERAL", GENERAL + ("features.",)), ("DEATHS", ("deaths.",)), ("GAME", ("game.",)), ("PAINT", ("paint.",))))


def views(r):
    in_save(r)
    m, v = pages(r), r.shared("18_views")
    r.window(*m.BIG)
    r.undo("call static:ForestOverlay.Game.MenuClose IfOpen", "wait 0.5")
    v.page(r, v.LINES)
    lib(r).click_all(r, "RUN LINES", of(r, "views.lines.", "views.thisrun.", "views.compared."))
    parts(r, "RUN LINES", "views.lines.", "views.thisrun.", "views.compared.")
    v.page(r, v.REPLAY)
    lib(r).click_all(r, "REPLAY", of(r, "views.replay."))
    parts(r, "REPLAY", "views.replay.")


def edit_hud(r):
    in_save(r)
    m, h = pages(r), edit(r)
    r.window(*m.BIG)
    for page, starts in (("timer", "edit.timer."), ("finish", "edit.results."), ("inputs", "edit.inputs.")):
        h.to(r, page)
        lib(r).click_all(r, "Edit HUD " + page, of(r, starts))
        parts(r, "Edit HUD " + page, starts)
    h.close(r)


LEFT = {"T-0759": "a death with each answer (round 4, steps 4 and 4p)", "T-0957": "the Practice edit rows: by hand"}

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
