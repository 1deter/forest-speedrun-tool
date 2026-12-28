exec(open("C:/ForestCopies/t96/rr.py").read())
N=sys.argv[1]; kinds=["armsy","male","male"]; T_="static:ForestOverlay.Game.GameProfiler Table"; DV=g.mod("debugview")
PATH=run("inspect #-182832")[0].lines[0] if len(sys.argv)<3 else sys.argv[2]
m=re.search(r"MaleCreepy_BASE3/(\S+)",PATH); print(m and m[1]); HP=m[1]; live={}
if X.on(r): X.leave(r)
def called(r,out):
    F35.awake(r); run("set static:Cheats NoEnemies false","wait 1.5")
    for i,k in enumerate(kinds): F35.call(r,k,4+i); run("wait 0.7")
    F35.angry(r)
    for l in run("type Animator 45 max=600")[0].lines:
        h=re.match(r"\s*(#-?\d+)",l)
        if not h or "[inactive]" in l or "ForestOverlay_Actor" in l: continue
        if "MaleCreepy_BASE3" in l: b=run("call %s Transform.Find %s"%(h[1],HP))[0]; live["armsy"]=re.search(r"#-?\d+",b.lines[0])[0]
        elif "mutant_male_BASE" in l and "male" not in live: b=run("call %s Animator.GetBoneTransform RightHand"%h[1])[0]; live["male"]=re.search(r"#-?\d+",b.lines[0])[0]
    print("live bones",live)
rows=[]
def burst(r,out):
    F35.angry(r); q=[S.elapsed(r)]+["get %s Transform.position"%h for h in live.values()]; f=FO/"live.txt"; f.write_text("\n".join(q*230))
    txt=g.call("run",{"file":str(f),"timeout_s":60},timeout=80); cur=[]
    for a in re.findall(r"Elapsed = ([\d.]+)|position = \((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)",txt):
        if a[0]: cur.append((float(a[0]),[]))
        elif cur: cur[-1][1].append(tuple(map(float,a[1:])))
    rows.append([x for x in cur if len(x[1])==len(live)]); print("burst %.2f to %.2f"%(cur[0][0],cur[-1][0]),flush=True)
def prof(r,out):
    run("set %s %s._profilerExtraCfg.Value overlay::SampleActors"%(e2e.PLUGIN,DV),"call %s %s.ToggleProfiler"%(e2e.PLUGIN,DV),"wait 0.5")
    n=int(g.get(T_,"_count") or 0); nm=run(*["get %s._names[%d]"%(T_,i) for i in range(n)]); ix=[i for i,b in enumerate(nm) if "SampleActors" in " ".join(b.lines)]; print("slots",ix,n)
    def rd(): return [[S.number(b) for b in run(*["get %s.%s[%d]"%(T_,f,i) for f in("_ticks","_calls","_maxTicks")])] for i in ix]
    a=rd(); F35.angry(r); run("wait 4"); F35.angry(r); run("wait 4"); z=rd(); out["prof"]=[a,z]; out["follow"]=g.get(e2e.PLUGIN,g.mod("runtimer")+"._actors.Following")
    run("call %s %s.ToggleProfiler"%(e2e.PLUGIN,DV),"set %s %s._profilerExtraCfg.Value \"\""%(e2e.PLUGIN,DV))
acts=[(1.0,called,None),(6,burst,None),(0,burst,None),(0,burst,None),(0,burst,None),(0,burst,None),(0,prof,None),(0,("wait 0.5",),"end")]
m0=mark(); out=S.film(r,N,acts,state={"hands":True}); r.cheats(NoEnemies=True); json.dump([rows,list(live)],open(FO/(N+"-live.json"),"w")); json.dump(out,open(FO/(N+"-out.json"),"w"))
import ctypes; q=ctypes.c_longlong(); ctypes.windll.kernel32.QueryPerformanceFrequency(ctypes.byref(q))
for a,z in zip(*out["prof"]): print("SampleActors ticks/calls/max",a,z,"-> mean ms",1000*(z[0]-a[0])/q.value/max(1,z[1]-a[1]) if z[1]>a[1] else "window turned","max ms",1000*z[2]/q.value)
print("following",out["follow"],"recorded",S.recorded(out,"actors")); fs=sorted((RUNS/N).glob("*.fpk")); print([(p.name,p.stat().st_size) for p in fs])
import shutil; shutil.copy(fs[-1],FO/(N+".run.fpk"))
for l in said(m0,"xception","[Error","[Warning"): print("LOG",l[:200])
