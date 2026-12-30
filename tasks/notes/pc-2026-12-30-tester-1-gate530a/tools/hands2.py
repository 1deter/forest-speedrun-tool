"""hands2.py: play-round's own start, local site and clean-up round a step that takes python from box/N.in until 'end'."""
import sys, importlib.util, os, time, traceback, glob, re
S=os.path.dirname(os.path.abspath(__file__)); R=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\friendly-neumann-b95fd5"
os.chdir(R); sys.path.insert(0,S)
sp=importlib.util.spec_from_file_location("play_round",R+r"\scripts\play-round.py"); P=importlib.util.module_from_spec(sp); sp.loader.exec_module(P); e2e=P.e2e
import lib as L
BOX=S+"/box"; os.makedirs(BOX,exist_ok=True)
for f in glob.glob(BOX+"/*"): os.remove(f)
def part(r):
    r.pad=None; r.now=time.time; r.rest=time.sleep; r.caption=lambda *a: None
    def trying(what,act):
        try: act()
        except Exception as e: print("not done:",what,e)
    r.trying=trying
    mod=P.load_file(P.ROUNDS/"showcase.py","rounds_showcase")
    env={"r":r,"mod":mod,"P":P,"S":mod.side(r),"x":mod.lib(r),"g":r.g,"time":time,"e2e":e2e,"re":re,"L":L}
    n=1; last=time.time(); r.say("    hands ready")
    while time.time()-last<3600:
        p=BOX+"/%d.in"%n
        if not os.path.exists(p): time.sleep(0.3); continue
        time.sleep(0.2); src=open(p,encoding="utf-8").read(); last=time.time()
        if src.strip()=="end": break
        out=open(BOX+"/%d.tmp"%n,"w",encoding="utf-8")
        def show(*a): print(*a,file=out,flush=True)
        def b(*lines):
            for q in r.g.run(*lines,errors_ok=True,timeout=300): show(time.strftime("%H:%M:%S"),q.cmd,"->","ERR "+str(q.error)[:200] if q.error else " | ".join(q.lines)[:700])
        env.update(show=show,b=b)
        try: exec(src,env)
        except BaseException: out.write(traceback.format_exc()[-1500:])
        out.close(); os.rename(BOX+"/%d.tmp"%n,BOX+"/%d.out"%n); n+=1
    r.by_hand("the hands steps")
class M: pass
m=M(); m.NAME="by hand"; m.FILES="both"; m.SITE={}; m.STEPS=[("h","by hand",[],part,False)]
P.find_round=lambda n: m
sys.exit(P.main(["98","--by","tester-1","--main","--slot","1","--wait","600"]+sys.argv[1:]))
