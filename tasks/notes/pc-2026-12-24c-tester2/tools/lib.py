import importlib.util as u,sys,os,re,time,datetime
from pathlib import Path
import g as _g
e2e=_g.e2e; R=Path(_g.R); SP=R/"tests/e2e/reports/t2"; SP.mkdir(parents=True,exist_ok=True)
s=u.spec_from_file_location("ab",str(R/"scripts/all-blueprints.py")); ab=u.module_from_spec(s); sys.modules["ab"]=ab; s.loader.exec_module(ab)
e2e.SLOT=5; P=e2e.PLUGIN; probe=ab.probe; said=ab.said
G=e2e.Game(); t=e2e.Context(G,e2e.Log(),None)
class A: slot=5; only=None; at=None; reach=240; frames=False
def folder(tag):
    f=SP/(tag+"-"+datetime.datetime.now().strftime("%H%M%S")); f.mkdir(); return f
class Session:
    """load slot 5, cheats, uploads as they are; puts slot/config/runs back at the end"""
    def __init__(s,tag,only,exact=True):
        A.only=only; s.f=folder(tag); s.T=ab.Test(t,s.f,A); s.exact=exact
    def __enter__(s):
        """t54: the game stays open and in the save between scripts; slot, config and runs go back by hand at the end"""
        s.took=False
        if not e2e.in_game(G): e2e.load_slot(t,5)
        elif os.environ.get("FRESH"): e2e.to_title(t); e2e.load_slot(t,5)
        G.run(*["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")],"tab close")
        s.M=s.T.run_module; G.run("call %s %s._timer.SelectComparison Best"%(P,s.M)); return s
    def __enter_old(s):
        s.locks=e2e.shared_locks(); s.lock=e2e.G.lock_name(str(e2e.GAME_ROOT)); s.took=s.locks.take(s.lock,"tester-2",wait=0.0,pid=os.getpid(),say=print)
        if "game: not running" in G.call("status"): G.call("game",{"action":"launch"})
        s.k=e2e.Hygiene(G); s.k.before()
        if e2e.in_game(G): e2e.to_title(t)
        e2e.load_slot(t,5)
        G.run(*["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")])
        s.M=s.T.run_module; G.run("call %s %s._timer.SelectComparison Best"%(P,s.M))
        return s
    def __exit__(s,*e): s.T.save()
    def __exit_old(s,*e):
        try:
            G.run(*["set static:Cheats %s false"%c for c in ("NoEnemies","Creative")],"release all",errors_ok=True)
            s.T.save(); s.k.after([])
            for p in s.k.problems: print("hygiene: PROBLEM",p)
        finally:
            if s.took: s.locks.release_lock(s.lock,"tester-2")
def shots(f,names):
    import shutil
    for n in names:
        p=e2e.CONFIG/"bridge"/(n+".png")
        for _ in range(25):
            if p.exists(): break
            time.sleep(.2)
        shutil.copy(p,f/(n+".png")); p.unlink()
