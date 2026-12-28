exec(open("C:/ForestCopies/t96/rr.py").read())
N="e2e-t96-f2"; 0 and run("call %s %s.ToggleProfiler"%(e2e.PLUGIN,g.mod("debugview")),'set %s %s._profilerExtraCfg.Value ""'%(e2e.PLUGIN,g.mod("debugview")))
txt=(e2e.BRIDGE/"out.txt").read_text("utf-8","replace"); bones={"#-212406":"armsy","#-161268":"male"}; seq=[]
for a in re.finditer(r"Elapsed = ([\d.]+)|get (#-?\d+) Transform\.position|position = \((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)",txt):
    if a[1]: seq.append((float(a[1]),{})); who=None
    elif a[2]: who=bones.get(a[2])
    elif seq and who: seq[-1][1][who]=tuple(map(float,a.groups()[2:])); who=None
rows=[x for x in seq if len(x[1])==2 and 11.4<x[0]<30.6]; json.dump(rows,open(FO/"f2-live.json","w")); print("live rows",len(rows),rows[0][0],rows[-1][0])
pick=rows[::7]
X.on(r) or S.show(r,N); C={}
for l in run("type Animator all max=600")[0].lines:
    if "ForestOverlay_Actor_m" in l: C.setdefault(re.search(r"Actor_(\w+)/",l)[1],[]).append(re.match(r"\s*(#-?\d+)",l)[1])
print({k:len(v) for k,v in C.items()}); HP="/".join("char_bnd_"+x+"_jnt" for x in "Spine1 Spine2 Spine3 Spine4 Spine5 L_UpperArm L_LowerArm L_Hand".split())
g1=lambda q:(re.findall(r"#-?\d+"," ".join(run(q)[0].lines[:1])) or [None])[-1]
A=[x for x in (g1("call %s Transform.Find %s"%(h,HP)) for h in C["male_creepy"]) if x]; M=[x for x in (g1("call %s Animator.GetBoneTransform RightHand"%h) for h in C["mutant_male"]) if x]; print("bones",len(A),len(M))
ck="%s._clock"%S.runner(r); P=re.compile(r"position = \((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)"); hs=A+M; per=4+len(hs)
for dt in (0.0,-0.008,-0.016):
    f=FO/"cmp.txt"; L=[]
    for t,_ in pick: L+=["set %s.T %.4f"%(ck,t+dt),"set %s._camSnap true"%S.runner(r),"echo n","echo n"]+["get %s Transform.position"%h for h in hs]
    f.write_text("\n".join(L)); v=[tuple(map(float,x)) for x in P.findall(g.call("run",{"file":str(f),"timeout_s":60},timeout=80))]
    if len(v)!=len(pick)*len(hs): print("count",len(v),len(pick)*len(hs)); continue
    ea=[];em=[]
    for i,(t,w) in enumerate(pick):
        q=v[i*len(hs):(i+1)*len(hs)]; ea.append((round(min(e2e.dist(x,w["armsy"]) for x in q[:len(A)]),2),t)); em.append((round(min(e2e.dist(x,w["male"]) for x in q[len(A):]),2),t))
    for n,e in(("armsy L hand",ea),("cannibal R hand",em)):
        s=sorted(x[0] for x in e); print("dt %+.3f %-15s median %.2f m, 90%% %.2f, worst %s"%(dt,n,s[len(s)//2],s[int(.9*len(s))],sorted(e)[::-1][:4]),flush=True)
X.leave(r)
