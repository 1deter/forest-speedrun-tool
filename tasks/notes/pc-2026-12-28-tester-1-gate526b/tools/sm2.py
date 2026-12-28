exec(open("C:/ForestCopies/t97/rr.py").read()); N="e2e-t97-g2"; import math
D=json.load(open(FO/(N+"-live.json"))); EN=D["enemies"]; ck="%s._clock"%S.runner(r); HP=open("C:/ForestCopies/t97/hp.txt").read().strip()
C=[]
for l in run("type Animator all max=600")[0].lines:
    m=re.match(r"\s*(#-?\d+)\s+(.*?)\s+\(",l)
    if m and "ForestOverlay_Actor_m" in l:
        k="armsy" if "male_creepy" in l else "male"
        b=run("call %s Transform.Find %s"%(m[1],HP) if k=="armsy" else "call %s Animator.GetBoneTransform RightHand"%m[1])[0]; f=run("call %s Animator.GetBoneTransform LeftFoot"%m[1],errors_ok=True)[0] if 0 else None
        x=re.search(r"#-?\d+",b.lines[0] if b.lines else ""); 
        if x: C.append((k,m[1],x[0]))
print("copies",[(k,h) for k,h,_ in C]); g3=re.compile(r"position = \((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)|_clock\.T = ([\d.]+)")
def go(lines):
    f=FO/"sm.txt"; f.write_text("\n".join(lines)); return g.call("run",{"file":str(f),"timeout_s":60},timeout=80)
if X.get(r,"_clock.Paused")!="True": run("call %s.TogglePause"%ck)
if sys.argv[1]=="cmp":
    R=D["rows"]; W=1+sum(2+len(e["rends"]) for e in EN); use=[i for i in range(len(R)-1) if R[i+1][0]-R[i][0]<.12][::int(sys.argv[2])]; L=[]; plan=[]
    for i in use:
        t,w=R[i]; dt=R[i+1][0]-t; j=0
        for e in EN:
            n=2+len(e["rends"]); c=[x for x in C if x[0]==e["kind"]]; th=t+dt*(j+2)/W   # one bridge line a frame: the hand is read j+2 lines after the clock
            L+=["set %s.T %.4f"%(ck,th),"set %s._camSnap true"%S.runner(r),"echo n","echo n"]+["get %s Transform.position"%h for _,a,b in c for h in(a,b)]
            plan.append((e,th,w[j],w[j+1],any(w[j+2:j+n]),len(c))); j+=n
    v=[]; 
    for k in range(0,len(L),1500): v+=[tuple(map(float,a.groups()[:3])) for a in g3.finditer(go(L[k:k+1500])) if a[1]]
    need=sum(2*p[5] for p in plan); print("readings",len(v),need); out=[]; at=0
    for e,th,lr,lh,vis,n in plan:
        q=v[at:at+2*n]; at+=2*n; b=min((d(q[2*a],lr),d(q[2*a+1],lh)) for a in range(n)); out.append((e["kind"],e["id"],th,vis,round(b[0],2),round(b[1],2)))
    json.dump(out,open(FO/"g2-cmp.json","w"))
    for e in EN:
        for vis in(True,False):
            z=[o for o in out if o[1]==e["id"] and o[3]==vis and o[4]<.6]; a=[o for o in out if o[1]==e["id"] and o[3]==vis]
            if z: h=sorted(o[5] for o in z); print(e["kind"],e["id"],"in view" if vis else "NOT in view","%d of %d readings with the root within 0.6 m | hand off: median %.2f, 90%% %.2f, worst %s"%(len(z),len(a),h[len(h)//2],h[int(.9*len(h))],sorted(((o[5],round(o[2],2)) for o in z),reverse=True)[:3]))
else:
    dot=lambda a,b:sum(x*y for x,y in zip(a,b))
    for t0,sp,n in((25.0,3,90),(37.0,3,90),(56.0,3,90),(25.6,0,90),(56.6,0,90)):
        run("set %s.T %.3f"%(ck,t0),"set %s._camSnap true"%S.runner(r),"set %s.SpeedIndex %d"%(ck,sp),"wait 0.4"); q=["get %s.T"%ck]+["get %s Transform.position"%h for _,a,b in C for h in(a,b)]
        rows=[]
        for a in g3.finditer(go(["call %s.TogglePause"%ck]+q*n+["call %s.TogglePause"%ck])):
            if a[4]: rows.append((float(a[4]),[]))
            elif rows: rows[-1][1].append(tuple(map(float,a.groups()[:3])))
        rows=[x for x in rows if len(x[1])==2*len(C)]; print("T %.2f to %.2f speed index %d, %d rows"%(rows[0][0],rows[-1][0],sp,len(rows)))
        for j,(k,h,_) in enumerate(C):
            for w,nm in((0,"root"),(1,"hand")):
                p=[x[1][2*j+w] for x in rows]; s=[tuple(b-a for a,b in zip(p[i],p[i+1])) for i in range(len(p)-1)]; way=sum(dot(x,x)**.5 for x in s)
                if way<.05: continue
                bad=[(round(rows[i][0],2),round(dot(s[i],s[i])**.5,3)) for i in range(1,len(s)-1) if dot(s[i],s[i])>4e-4 and dot(s[i],s[i-1])<0 and dot(s[i],s[i+1])<0]
                print("  %-5s %s %s way %.2f largest step %.3f single steps back %s"%(k,h,nm,way,max(dot(x,x)**.5 for x in s),bad[:6]))
    run("set %s.SpeedIndex 3"%ck)
