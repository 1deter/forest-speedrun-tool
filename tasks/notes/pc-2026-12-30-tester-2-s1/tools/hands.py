"""hands.py: play-round's own start, set-up and clean-up round one step that takes python from box/N.in until 'end'."""
import sys,os,time,traceback,glob,importlib.util
S=os.path.dirname(os.path.abspath(__file__)); R=os.environ["HROOT"]; os.chdir(R); sys.path[:0]=[R+"/scripts",S]
import guard,cap,win
sp=importlib.util.spec_from_file_location("playround",R+"/scripts/play-round.py"); P=importlib.util.module_from_spec(sp); sp.loader.exec_module(P)
assert P.e2e.load_slot is guard.load_slot
BOX=S+"/box"
for f in glob.glob(BOX+"/*"): os.remove(f)
NUM=int(sys.argv[1])
def pic(name,box=None,w=1280):
    im=cap.grab(win.mine()); im.save(S+"/pics/"+name+".png")
    if box: W,H=im.size; im=im.crop((int(box[0]*W),int(box[1]*H),int(box[2]*W),int(box[3]*H)))
    im.thumbnail((w,w)); im.save(S+"/pics/"+name+".jpg",quality=82); return im.size
def hands(r):
    g=r.g; env={"r":r,"g":g,"pic":pic,"P":P,"e2e":P.e2e,"x":r.shared("replays"),"time":time,"S":S,"NUM":NUM}
    n=1; last=time.time(); r.say("hands ready"); r.by_hand("hands")
    while time.time()-last<3600:
        p=BOX+"/%d.in"%n
        if not os.path.exists(p): time.sleep(0.2); continue
        time.sleep(0.1); src=open(p,encoding="utf-8").read(); last=time.time()
        if src.strip()=="end": return
        out=open(BOX+"/%d.tmp"%n,"w",encoding="utf-8")
        def show(*a): print(*a,file=out,flush=True)
        def b(*lines):
            for q in g.run(*lines,errors_ok=True,timeout=300): show(q.cmd[:110],"->","ERR "+str(q.error)[:200] if q.error else " | ".join(q.lines)[:600])
        env.update(show=show,b=b)
        try: exec(src,env)
        except BaseException as e: out.write(traceback.format_exc()[-900:])
        out.close(); os.rename(BOX+"/%d.tmp"%n,BOX+"/%d.out"%n); n+=1
of=P.find_round
def fr(n):
    m=of(n); m.STEPS=[("hands","by hand",[],hands,True)]; m.PRACTICE=()
    if "START" in os.environ: m.START=os.environ["START"]
    return m
P.find_round=fr
P.kept_file=lambda n: __import__("pathlib").Path(S)/"kept.json"
sys.exit(P.main([str(NUM),"--alone","--slot","5","--by","tester-2","--wait","60"]+sys.argv[2:]))
