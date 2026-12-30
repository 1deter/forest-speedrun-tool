"""hands.py: a start of the showcase with one part: films at the water line and at a berry, then takes bridge lines and python from S/in/N.txt until 'end'."""
import sys, importlib.util, os, time, traceback, glob
S=os.path.dirname(os.path.abspath(__file__))
R=os.environ.get("HROOT",r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\modest-mayer-cdf437")
os.chdir(R)
sp=importlib.util.spec_from_file_location("showmain",R+r"\scripts\replay-showcase.py"); M=importlib.util.module_from_spec(sp); sp.loader.exec_module(M)
P=M.P; old=P.load_file
BOX=S+"/box"; os.makedirs(BOX,exist_ok=True)
for f in glob.glob(BOX+"/*"): os.remove(f)
sys.path.insert(0,S)
import cap
def pic(name,box=None):
    im=cap.grab(cap.u.FindWindowW('UnityWndClass','TheForest'))
    if box:
        w,h=im.size; im=im.crop((int(box[0]*w),int(box[1]*h),int(box[2]*w),int(box[3]*h)))
    im.save(S+"/pics/"+name+".png"); return im
def make(mod):
    def part(r):
        env={"r":r,"mod":mod,"pic":pic,"M":M,"P":P,"s":mod.side(r),"x":mod.lib(r),"g":r.g,"time":time}
        n=1; last=time.time()
        r.say("    hands ready")
        while time.time()-last<3600:
            p=BOX+"/%d.in"%n
            if not os.path.exists(p): time.sleep(0.3); continue
            time.sleep(0.2); src=open(p,encoding="utf-8").read(); last=time.time()
            if src.strip()=="end": return
            out=open(BOX+"/%d.tmp"%n,"w",encoding="utf-8")
            def show(*a): print(*a,file=out,flush=True)
            def b(*lines):
                for q in r.g.run(*lines,errors_ok=True,timeout=300): show(time.strftime("%H:%M:%S"),q.cmd,"->","ERR "+str(q.error)[:200] if q.error else " | ".join(q.lines)[:700])
            env.update(show=show,b=b)
            try: exec(src,env)
            except M.Skipped: raise
            except Exception: out.write(traceback.format_exc()[-1500:])
            out.close(); os.rename(BOX+"/%d.tmp"%n,BOX+"/%d.out"%n); n+=1
    return part
def load(path,name):
    mod=old(path,name)
    if name=="rounds_showcase": mod.PARTS=[("hands","BY HAND",3.0,make(mod))]
    return mod
P.load_file=load
import guard
class NoAlone:   # `alone` is taken by hand, for the steps that press real keys
    def __init__(s,L): s.L=L
    def __getattr__(s,n): return getattr(s.L,n)
    def take(s,name,*a,**k): return False if name=="alone" else s.L.take(name,*a,**k)
_sl=M.e2e.shared_locks; M.e2e.shared_locks=lambda: NoAlone(_sl())
sys.exit(M.main(["--by","tester-1","--main","--slot","1","--wait","3000"]+sys.argv[1:]))
