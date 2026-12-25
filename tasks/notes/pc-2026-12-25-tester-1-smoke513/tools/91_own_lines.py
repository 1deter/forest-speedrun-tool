"""Round 91: how often the log says "Runs tab: own runs of" (T-2114 item 13). Tester's own."""
import re

import e2e

NAME = "how often the own runs are read"
FILES = "run"
START = "title"
SITE = {"zz-bravo": "name = ZZ Bravo\ndifficulty = normal\nversion = 0\nstart = newgame\ncreative = any\nstatus = published\nclock = control\nend = event first-input"}


def often(r):
    m, two = r.shared("01_run_menus"), r.shared("02_clean_run")

    def lines(mark):
        return [x.strip() for x in re.findall(r"Runs tab: own runs of ([^\r\n]*)", r.said(mark) or "")]

    def opened(what, stay):
        mark = r.mark()
        m.open_runs(r)
        m.call(r, "GoToList")
        r.g.run("wait 6")
        first = lines(mark)
        r.read("%s: the lines in the first seconds" % what, "each category once", first, lambda v: len(v) > 0 and len(v) == len(set(x.split(":")[0] for x in v)))
        r.g.run("wait %d" % stay)
        r.read("%s: %d s later, the tab still open" % (what, stay), "no more lines", len(lines(mark)) - len(first), lambda v: v == 0)
        r.look("the list: " + what, r.shot("own-" + re.sub(r"\W+", "-", what)))
        r.g.run("tab close", "wait 0.5")

    opened("title, first opening", 30)
    opened("title, second opening", 10)
    mark = r.mark()
    m.a_run(r, "zz-bravo Normal planecrashPos3", 2)
    r.g.run("wait 20")
    r.read("a run finished, 20 s with the tab closed", "at most one for the category", lines(mark), lambda v: len(v) <= 1)
    opened("after the run", 20)
    two.free(r)


STEPS = [("1", "openings of the tab and a finished run", ["T-2542"], often, False)]
