exec(open("C:/ForestCopies/t97/rr.py").read())
N=sys.argv[1]; kinds=["armsy","male","male"]; E=[]; rows=[]; HP="PLACEHOLDER"; import math
HP=open("C:/ForestCopies/t97/hp.txt").read().strip()
if X.on(r): X.leave(r)
def called(r,out):
    F35.awake(r); run("set static:Cheats NoEnemies false","wait 1")
    for i,k in enumerate(kinds): F35.call(r,k,5+i); run("wait 0.7")
    run("wait 2"); F35.angry(r)
    print("near",[l.strip()[:90] for l in run("type Animator 60 max=600")[0].lines if re.search("mutant|creep",l,re.I)])
    sk=run("type SkinnedMeshRenderer 45 max=600")[0].lines
    for l in run("type Animator 45 max=600")[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(.*?)\s+\(",l)
        if not h or "[inactive]" in l or "ForestOverlay_Actor" in l: continue
        if "MaleCreepy_BASE3" in l: b=run("call %s Transform.Find %s"%(h[1],HP))[0]; k="armsy"
        elif "mutant_male_BASE" in l: b=run("call %s Animator.GetBoneTransform RightHand"%h[1])[0]; k="male"
        else: continue
        bone=re.search(r"#-?\d+",b.lines[0]) if b.lines else None
        if not bone: print("no bone",l[:150],b.error); continue
        rs=[re.match(r"\s*(#-?\d+)",x)[1] for x in sk if h[2]+"/" in x and "[inactive]" not in x]
        cm=run("get %s Animator.cullingMode"%h[1],"get %s Animator.speed"%h[1])
        E.append(dict(kind=k,id=h[1],path=h[2],hand=bone[0],rends=rs[:2],culling=S.value(cm[0]),speed=S.value(cm[1])))
    for e in E: print(e)
    print("sample skin lines",sk[:3])
def face(r):
    n=[S.PLACE.search(b.lines[0]) for b in run(*["get %s Transform.position"%e["id"] for e in E],errors_ok=True) if b.lines] if 0 else [b.lines and P.search(b.lines[0]) for b in run(*["get %s Transform.position"%e["id"] for e in E])]
    me=vec("player Transform.position"); q=[tuple(map(float,m.groups())) for m in n if m]
    if not q: return
    a=min(q,key=lambda p:d(p,me)); yaw=math.degrees(math.atan2(a[0]-me[0],a[2]-me[2]))%360
    run("tp %.2f %.2f %.2f %.0f"%(*me,yaw),*tilt(4))
def vec(q): return tuple(float(v) for v in P.search(run("get "+q)[0].lines[0]).groups())
def burst(r,out):
    F35.angry(r); face(r); q=[S.elapsed(r)]
    for e in E: q+=["get %s Transform.position"%e["id"],"get %s Transform.position"%e["hand"]]+["get %s Renderer.isVisible"%x for x in e["rends"]]
    f=FO/"live.txt"; f.write_text("\n".join(q*60)); txt=g.call("run",{"file":str(f),"timeout_s":60},timeout=80); cur=[]
    for a in re.findall(r"Elapsed = ([\d.]+)|position = \((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)|isVisible = (\w+)",txt):
        if a[0]: cur.append((float(a[0]),[]))
        elif cur: cur[-1][1].append(a[4]=="True" if a[4] else tuple(map(float,a[1:4])))
    rows.extend(x for x in cur if len(x[1])==len(q)-1); print("burst %.2f to %.2f"%(cur[0][0],cur[-1][0]) if cur else txt[:200],flush=True)
acts=[(1.0,called,None)]+[(0,burst,None)]*11+[(0,("wait 0.3",),"end")]
m0=mark(); out=S.film(r,N,acts,state={"hands":True}); r.cheats(NoEnemies=True); json.dump({"enemies":E,"rows":rows},open(FO/(N+"-live.json"),"w")); json.dump(out,open(FO/(N+"-out.json"),"w"))
fs=sorted((RUNS/N).glob("*.fpk")); print([(p.name,p.stat().st_size) for p in fs],"rows",len(rows))
import shutil; shutil.copy(fs[-1],FO/(N+".run.fpk"))
for l in said(m0,"xception","[Error","[Warning"): print("LOG",l[:200])
