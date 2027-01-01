"""The Release build's run file alone in the test copy, on a local site, with no test bridge (T-0644). In the background:
    python release-hand.py > ../release.log
It takes the locks, keeps the settings and the window size, starts the local site and the game and waits until the file `end`
stands beside it and the game was closed by its own exit; then everything goes back. `ask <path>` lines in the file `q` are
answered by the site into `a`. One category: a new game in Creative, its end a building (see SITE)."""
import sys, time, types, threading, subprocess, os, importlib.util, contextlib, json
from pathlib import Path
HERE=Path(__file__).resolve().parent; ROOT=HERE.parents[3]; sys.path.insert(0,str(ROOT/"scripts"))
import e2e, round_site, unity_prefs
def load(n,p):
    s=importlib.util.spec_from_file_location(n,str(p)); m=importlib.util.module_from_spec(s); s.loader.exec_module(m); return m
P=load("play_round",ROOT/"scripts"/"play-round.py")
end=sys.argv[1] if len(sys.argv)>1 else "crafted-bomb-timed"
mod=types.SimpleNamespace(SITE={"zz-keys":"name = ZZ Keys\ndifficulty = any\nversion = 0\nstart = newgame\ncreative = any\nstatus = published\nclock = control\nend = event "+end})
def say(t): print(t,flush=True)
L=e2e.shared_locks(); took=[]; lock=e2e.G.lock_name(str(e2e.GAME_ROOT)); g=P.LoggedGame(); e2e.ensure_cli()
up=lambda: "game: not running" not in g.call("status")
for f in ("end","q","a"): (HERE/f).unlink(missing_ok=True)
try:
    for n in ("alone",lock):
        if L.take(n,"tester-2",wait=60,pid=None if n=="alone" else os.getpid(),say=say): took.append(n)
    if up(): raise SystemExit("a game runs: not started")
    folder=e2e.REPORTS/("release-"+time.strftime("%Y%m%d-%H%M%S")); folder.mkdir(parents=True)
    settings=round_site.Settings(True,say); size=unity_prefs.SavedWindow(True,say,lock,str(e2e.GAME_ROOT)); ready=None
    try:
        r=subprocess.run(["powershell","-NoProfile","-ExecutionPolicy","Bypass","-File",str(ROOT/"scripts"/"deploy.ps1"),"-GameRoot",str(e2e.GAME_ROOT),"-Release","-NoPractice"],capture_output=True,text=True,cwd=str(ROOT))
        say("deploy: %d %s"%(r.returncode,(r.stdout+r.stderr).strip()[-200:]))
        if r.returncode: raise SystemExit("no deploy")
        ready=round_site.Prepared(mod,folder)
        t=e2e.CFG.read_text("utf-8-sig"); V={("Site","SendRuns"):"true",("Site","SendRunAttempts"):"true"};
        e2e.CFG.write_text(round_site.with_values(t,V),encoding="utf-8")
        say("site "+ready.site.url)
        def go():
            with contextlib.suppress(BaseException): g.call("game",{"action":"launch","via":"exe"})
        threading.Thread(target=go,daemon=True).start(); say("game started"); t0=time.time()
        while not (HERE/"end").exists() and time.time()-t0<2400:
            q=HERE/"q"
            if q.exists():
                out=[]
                for p in q.read_text().split("\n"):
                    if p.strip(): out.append("%s -> %s"%(p,ready.site.http("GET",p.strip(),admin=True) if p[0]=="/" else ready.site.asked[-40:]))
                (HERE/"a").write_text("\n".join(out),encoding="utf-8"); q.unlink()
            time.sleep(0.5)
        say("ending"); t0=time.time()
        while up() and time.time()-t0<60: time.sleep(1)
    finally:
        shut=not up(); say("game closed: %s"%shut); pr=[]
        try:
            if ready: pr+=ready.close()
        finally:
            pr+=settings.back(shut); pr+=size.back(shut)
        for p in pr: say("PROBLEM "+p)
finally:
    for n in took[::-1]: L.release_lock(n,"tester-2")
    say("locks given back: %s"%took)
