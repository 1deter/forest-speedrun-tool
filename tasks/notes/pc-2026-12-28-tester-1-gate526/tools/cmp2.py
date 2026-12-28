s=open("C:/ForestCopies/t96/cmp.py").read(); s=s[:s.index("for dt in")].replace("txt=(e2e","0 and (e2e").replace("bones={","0;bones={")
i=s.index("txt=" ) if "txt=" in s else 0
exec(open("C:/ForestCopies/t96/rr.py").read()); N="e2e-t96-f2"; rows=json.load(open(FO/"f2-live.json")); pick=rows[::7]
exec(s[s.index("X.on(r) or"):])
roots=C["male_creepy"]; hs=A+roots; per=len(hs); f=FO/"cmp2.txt"; L=[]
for t,_ in pick: L+=["set %s.T %.4f"%(ck,t),"set %s._camSnap true"%S.runner(r),"echo n","echo n"]+["get %s Transform.position"%h for h in hs]
f.write_text("\n".join(L)); v=[tuple(map(float,x)) for x in P.findall(g.call("run",{"file":str(f),"timeout_s":60},timeout=80))]
run_=[l.split("|") for l in open(FO/(N+".run"),encoding="utf-8-sig").read().splitlines()]
print([p[:4] for p in run_ if p[0]=="x"], "life", [(p[1:4]) for p in run_ if p[0] in("xl",)][:12])
last=None
for i,(t,w) in enumerate(pick):
    q=v[i*per:(i+1)*per]; e=[round(e2e.dist(x,w["armsy"]),2) for x in q[:len(A)]]; b=min(e)>.3
    if b!=last or b and i%4==0: print("%.2f"%t,"hand off",e,"live hand",w["armsy"],"copy hands",q[:len(A)],"copy roots",[tuple(round(c,1) for c in x) for x in q[len(A):]]); last=b
