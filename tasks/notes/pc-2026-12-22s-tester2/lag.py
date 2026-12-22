import sys,io,contextlib
with contextlib.redirect_stdout(io.StringIO()): import cmp
for k,r in (x.split("=") for x in sys.argv[3:]):
    o=[]
    for ms in range(-60,61,5):
        E=[]
        for s in cmp.P[k][::4]:
            q=cmp.at(cmp.R[r],s[0]+ms/1000)
            if q: E.append((cmp.math.dist(q[0][:3],s[2][:3]),cmp.math.dist(q[0][4:],s[2][4:])))
        a=sorted(e[0] for e in E); h=sorted(e[1] for e in E); n=len(a)
        o.append((a[int(n*.99)],ms,a[n//2],a[-1],h[int(n*.95)],h[-1]))
    b=min(o); print(k,"best offset %d ms: pos cm p99 %.1f med %.1f max %.1f | hand p95 %.1f max %.1f"%(b[1],*(100*x for x in (b[0],b[2],b[3],b[4],b[5]))))
