exec(open("C:/ForestCopies/t97/rr.py").read())
import gzip,shutil
K=e2e.ROOT/"tasks/notes/pc-2026-12-22-tester-1l/tools/keep"; f=r.shared("files")
Y=X.calm(r)
[e2e.segments(r.context(),re.sub(r"(?m)^name .*","name     = "+i,(K/("zz-t"+i[3:]+".txt")).read_text("utf-8-sig"))) for i in ("zzt153","zzt119w")]
for s in("zzt153","zzt119w"): (RUNS/s).mkdir(parents=True,exist_ok=True)
for p in (K/"zzt153").glob("*.run"): shutil.copy(p,RUNS/"zzt153"/p.name)
(RUNS/"zzt119w"/"20261222_144657_33.694.run").write_bytes(gzip.open(e2e.ROOT/"tasks/notes/pc-2026-12-22-tester-1v/fight-r1.run.gz").read())
ck="%s._clock"%S.runner(r)
for s,ts in(("zzt153",(4,)),("zzt119w",(6,13,20,27))):
    m0=mark(); 
    try: X.watch(r,s)
    except Exception as x: print(s,"WATCH:",str(x)[:300]); print(said(m0,"ttempt","zzt","atch")[:8]); continue
    a=[]
    for i in range(3): a.append((round(time.time(),2),X.get(r,"_clock.T"))); run("wait 1")
    print(s,"playing by itself (wall, T):",a,"paused",X.get(r,"_clock.Paused"))
    for t in ts:
        run("set %s.T %.2f"%(ck,t),"set %s._camSnap true"%S.runner(r),"wait 0.6"); print("  T",X.get(r,"_clock.T"),"copies",len(F35.bodies(r,live=False)) if s=="zzt119w" else "-"); shot("old-%s-%d"%(s,t))
    X.leave(r); time.sleep(2); shot("old-%s-left"%s); print("  on after leave:",X.on(r),"walks, m",X.free(r))
    for l in said(m0,"eplay actors","Replay camera","Replay start","xception","[Error","[Warning","not found"): print("  LOG",l[:230])
n=["old-zzt153-4","old-zzt153-left","old-zzt119w-6","old-zzt119w-13","old-zzt119w-20","old-zzt119w-27","old-zzt119w-left"]
n=[i for i in n if __import__("os").path.exists("C:/ForestCopies/t97/out/%s.jpg"%i)]; sheet(*n)
i=Image.open("C:/ForestCopies/t97/out/sheet-%s.jpg"%n[0]); i.thumbnail((1200,1300)); i.save("C:/ForestCopies/t97/out/v.jpg",quality=85)
