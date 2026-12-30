"""hands.py: one start of the copy with a round's own locks, guard and clean-up; the steps come as python files box/N.in, answers in box/N.out; 'end' ends it.
Before the first load of each start the slot list is pictured (pics/slots-N.png) and nothing loads until box/slots-ok-N exists (written after looking)."""
import sys, os, time, traceback, glob, importlib.util
S = os.path.dirname(os.path.abspath(__file__)); R = os.getcwd()
sys.path[:0] = [S, R + "/scripts"]
import e2e, cap, win
sp = importlib.util.spec_from_file_location("playround", R + "/scripts/play-round.py"); P = importlib.util.module_from_spec(sp); sp.loader.exec_module(P)
BOX, PICS = S + "/box", S + "/pics"
for f in glob.glob(BOX + "/*"): os.remove(f)
asked, last = [0], [None]
_ls = e2e.load_slot
def load_slot(t, slot=e2e.SLOT, timeout=150):
    g = t.game
    if e2e.in_game(g): return
    h = win.mine()
    if last[0] != h:                       # a new start of the game: look at the list first
        n = asked[0] = asked[0] + 1
        ts = "\n".join(g.run("type TitleScreen")[0].lines)
        import re
        a = "#" + re.search(r"#(-?\d+)", ts).group(1)
        g.run("call %s TitleScreen.OnLoad" % a, "wait 2")
        cap.grab(h).save(PICS + "/slots-%d.png" % n)
        ok, no, end = BOX + "/slots-ok-%d" % n, BOX + "/slots-no-%d" % n, time.time() + 420
        while not os.path.exists(ok):
            if os.path.exists(no) or time.time() > end: raise e2e.Abort("the slot list was not approved")
            time.sleep(0.3)
        last[0] = h
    return _ls(t, slot, timeout)
e2e.load_slot = load_slot
def pic(name):
    im = cap.grab(win.mine()); im.save(PICS + "/" + name + ".png"); return im
def hands(r):
    env = {"r": r, "P": P, "e2e": e2e, "pic": pic, "g": r.g, "time": time, "PICS": PICS}
    def step(mod, sid):
        """a round's own step, unwound after"""
        m = r.shared(mod); fn = [s for s in m.STEPS if s[0] == sid][0][3]; r.step = mod[:2] + "-" + sid
        try: fn(r)
        except (P.NotRead, e2e.Fail) as e: r._line(P.NOT_READ, sid, read="stopped: %s" % P.short(e, 300))
        finally: print("left:", r.unwind())
    env["step"] = step
    n, seen = 1, time.time(); r.say("    hands ready")
    while time.time() - seen < 1200:
        p = BOX + "/%d.in" % n
        if not os.path.exists(p): time.sleep(0.2); continue
        time.sleep(0.1); src = open(p, encoding="utf-8").read(); r.step = "h%d" % n
        if src.strip() == "end": return
        out = open(BOX + "/%d.tmp" % n, "w", encoding="utf-8")
        def show(*a): print(*a, file=out, flush=True)
        def b(*lines):
            for q in r.g.run(*lines, errors_ok=True, timeout=300): show(q.cmd, "->", "ERR " + str(q.error)[:300] if q.error else " | ".join(q.lines)[:1500])
        env.update(show=show, b=b); had = len(r.lines)
        try: exec(src, env)
        except e2e.Abort: out.close(); raise
        except Exception: out.write(traceback.format_exc()[-1500:])
        for l in r.lines[had:]: show(P.show(l))
        out.close(); os.rename(BOX + "/%d.tmp" % n, BOX + "/%d.out" % n); n += 1; seen = time.time()
mod = P.find_round(35)
mod.STEPS = [("h", "by hand, session 2", ["T-1074"], hands, False)]
P.find_round = lambda n: mod
sys.exit(P.main(["35", "--by", "tester-2", "--slot", "5", "--wait", "7000"]))
