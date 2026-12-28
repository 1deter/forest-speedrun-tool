exec(open("C:/ForestCopies/t96/rr.py").read())
B=json.loads(sys.argv[1]); PLAN=json.loads(sys.argv[2]); ck="%s._clock"%S.runner(r); rot=re.compile(r"\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)")
allr=[]
def trace(t0,speed,cap):
    if X.get(r,"_clock.Paused")!="True": run("call %s.TogglePause"%ck)
    run("set %s.T %.3f"%(ck,t0),"set %s._camSnap true"%S.runner(r),"set %s.SpeedIndex %d"%(ck,speed),"wait 0.5")
    q=["get %s.T"%ck]+["get %s Transform.position"%h for h in B.values()]; n=cap//len(q)
    f=FO/"trace.txt"; f.write_text("\n".join(["call %s.TogglePause"%ck]+q*n+["call %s.TogglePause"%ck]))
    txt=g.call("run",{"file":str(f),"timeout_s":100},timeout=120)
    v=re.findall(r"_clock\.T = ([\d.]+)|position = \((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)",txt); rows=[]
    for a in v:
        if a[0]: rows.append((float(a[0]),[]))
        elif rows: rows[-1][1].append(tuple(map(float,a[1:])))
    rows=[x for x in rows if len(x[1])==len(B)]; print("T %.2f to %.2f, speed index %d, %d rows of %d"%(rows[0][0],rows[-1][0],speed,len(rows),n),flush=True); allr.append((speed,rows)); return rows
dot=lambda a,b:sum(x*y for x,y in zip(a,b))
for t0,sp,cap in PLAN:
    rows=trace(t0,sp,cap)
    for j,k in enumerate(B):
        P=[p[j] for _,p in rows]; s=[tuple(b-a for a,b in zip(P[i],P[i+1])) for i in range(len(P)-1)]; bad=[]
        for i in range(1,len(s)-1):
            l=dot(s[i],s[i])**.5
            if l>.02 and dot(s[i],s[i-1])<0 and dot(s[i],s[i+1])<0: bad.append((rows[i][0],round(l,3)))
        print("   %-16s way %.1f m, largest step %.3f, jerks back %s"%(k,sum(dot(x,x)**.5 for x in s),max(dot(x,x)**.5 for x in s),bad[:8]),flush=True)
json.dump(allr,open("C:/ForestCopies/t96/r/trace.json","w")); run("set %s.SpeedIndex 3"%ck)
