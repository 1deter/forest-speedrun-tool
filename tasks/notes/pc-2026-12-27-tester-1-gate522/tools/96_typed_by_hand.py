"""T-2134.md session 1, by hand: T-2133's `pa` and `n` with real keys, T-2615's two pictures. play-round.py 96 --alone"""
import e2e

NAME = "The typed line: key names, its panel"
FILES = "both"
START = "title"
SPOT, RUN = "e2e-r21-spot", "e2e-r21-run"
CODE = dict(zip("qwertyuiop", "10 11 12 13 14 15 16 17 18 19".split()))
CODE.update(zip("asdfghjkl", "1e 1f 20 21 22 23 24 25 26".split()))
CODE.update(zip("zxcvbnm", "2c 2d 2e 2f 30 31 32".split()))
CODE[" "] = "39"


def base(r):
    return r.shared("21_menu_words") if (e2e.ROOT / "tests/rounds/21_menu_words.py").exists() else r.shared(next((e2e.ROOT / "tests" / "rounds").glob("21_*.py")).stem)


def real_line(r, t, l, text):
    t.key(r, t.SLASH)
    if not l.is_open(r):
        r.stop("`/` did not open the line")
    for c in text:
        r.real("key", 0, CODE[c], 0.04)
    r.g.run("wait 0.4")
    return l.get(r, "_s.Edit.Text")


def keys(r):
    b = base(r)
    l, x, t = b.line(r), b.lib(r), b.typed20(r)
    b.ready(r)
    r.undo('call %s "rebind replay pause default" true' % l.path(r, "Execute"))
    for word, want in (("p", "SPACE > P"), ("space", "P > SPACE"), ("pa", "PAUSE"), ("n", "> N"), ("space", "N > SPACE")):
        at = r.mark()
        typed = real_line(r, t, l, "rebind replay pause " + word)
        s = l.state(r)
        pic = r.shot("rebind-" + word)
        t.key(r, t.ENTER, wait=0.8)
        said = [y for y in r.said(at).splitlines() if "PAUSE" in y.upper()]
        answer = l.get(r, "_s.Result")
        if l.is_open(r):
            l.close(r)
        r.read("typed `%s` and ENTER: text, first row, ghost; the answer; the log" % typed, want, [s["first"], s["ghost"], answer, said[-3:]],
               lambda v, want=want: want.lower() in str(v[2:]).lower().replace("  ", " ") and "none" not in str(v[2:]).lower())
        r.look("the line before ENTER", pic)


def panel(r):
    b = base(r)
    l, x, t, p = b.line(r), b.lib(r), b.typed20(r), r.shared("practice_page")
    b.ready(r)
    x.run_of(r, RUN, state=False)
    for sid in (RUN,):
        p.show(r, sid)
        r.shot("page")
        t.key(r, t.SLASH)
        r.look("over a spot's page: none of its words through the line or ENTER Run", "page", r.shot("over-page"))
        l.put(r, "rebind")
        r.look("the same with a word typed", r.shot("over-page-typed"))
        t.key(r, t.ESC)
        if l.is_open(r):
            l.close(r)
    r.g.run("tab close", "wait 0.6")
    r.shot("game")
    t.key(r, t.SLASH)
    r.look("over the game: the world shows faintly through", "game", r.shot("over-game"))
    l.put(r, "rebind")
    r.look("the same with a word typed", r.shot("over-game-typed"))
    l.close(r)


STEPS = [
    ("k", "pa and n by real keys", ["T-2133"], keys, True),
    ("p", "the panel's look", ["T-2615"], panel, True),
]
LEFT = {}
