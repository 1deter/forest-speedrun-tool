"""Round 53: the first five menu pages beside their mocks (final-test-plan.md, rounds 18, 44 and 45), by what
tests/rounds/pages.py does with a page. The others are in their own rounds. Played by scripts/play-round.py."""
import e2e

NAME = "menu pages beside their mocks (first five)"
FILES = "both"
SITE = {}     # a config and folder of the round's own, also in the main install
START = "title"


def lib(r):
    return r.shared("pages")


def keys(r):
    p = lib(r)
    got = p.beside(r, "settings-keys", ["RESET ALL KEYS", "PRACTICE AND RUNS"], (p.BIG, p.NARROW, p.WIDE))
    every = p.texts_of(got[p.BIG])
    r.read("KEYS: pages PERFORMANCE and LOADS", "neither", sorted(every & {"PERFORMANCE", "LOADS"}), lambda v: v == [])
    r.read("KEYS at 1920x1080: the upright line between the columns", "one", p.M.column_lines(got[p.BIG][0]), lambda v: len(v) >= 1)


def general(r):
    p = lib(r)
    got = p.beside(r, "settings-general", ["OVERLAY FEATURES"])
    r.read("GENERAL: a Refresh lists row", "none", [t for t in sorted(p.texts_of(got[p.BIG]) | p.texts_of(got[p.NARROW])) if t.startswith("REFRESH")], lambda v: v == [])
    r.read("GENERAL at 1920x1080: screens to its end, the upright line", "1, at least one line", [len(got[p.BIG]), p.M.column_lines(got[p.BIG][0])], lambda v: v[0] == 1 and len(v[1]) >= 1)
    r.read("GENERAL at 1024x768 (one column): an upright line", "none", p.M.column_lines(got[p.NARROW][0]), lambda v: v == [])


def deaths(r):
    lib(r).beside(r, "settings-deaths", ["ON DEATH", "CAVE CAPTURE"])


def game(r):
    lib(r).beside(r, "settings-game", ["GOD MODE"])


def world(r):
    e2e.load_slot(r.context(), e2e.SLOT)
    for shown in ("_draw.ShowColliders", "_draw.ShowTriggers"):   # as the mock has them
        r.set("debugview", shown, "true")
    r.g.run("wait 1")
    lib(r).beside(r, "views-world", ["NOCLIP", "WIREFRAME"], module="debugview",
                  then=lambda: r.g.run("set %s %s._page 0" % (e2e.PLUGIN, r.g.mod("debugview")), "wait 0.6"))


# What a still picture of the page at rest can't show.
CLICKS = "each control clicked and its setting saved"
LEFT = {"T-0748": "the page with the run file alone, " + CLICKS, "T-0984": "the online lists refreshing by themselves",
        "T-0759": "each answer clicked, a death with each, the run file alone", "T-0781": "PAINT, " + CLICKS, "T-0955": "PAINT, " + CLICKS,
        "T-0763": "RUN LINES and REPLAY, the preview following its rows", "T-0451": "flying, Go to, Fullbright (T-0451's own steps)"}

STEPS = [
    ("1", "Settings > KEYS", ["T-0808", "T-1402", "T-0807"], keys, False),
    ("2", "Settings > GENERAL", ["T-0748", "T-0960", "T-0963", "T-0964", "T-0984"], general, False),
    ("3", "Settings > DEATHS", ["T-0759", "T-0781"], deaths, False),
    ("4", "Settings > GAME", ["T-0781", "T-0955"], game, False),
    ("5", "Views > WORLD, slot 1 loaded", ["T-0763", "T-0451"], world, False),
]
