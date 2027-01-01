def line(sid,tag,n=14,gap=0.12,full=False,spots=((518.2,-5.9),(521.0,-20.9),(526.0,4.0))):
    q=g.run("release all","restore %s-src%s"%(sid," load" if full else ""),*(["get %s time"%UT,"get %s PlacedTime"%SP,"get %s Restoring"%SP,"type mutantScriptSetup 70 max=20","wait %g"%gap]*n),timeout=300); show(tag)
    for i in range(n):
        a=q[2+5*i:7+5*i]; ps=[tuple(float(v) for v in S.PLACE.search(l).groups()) for l in a[3].lines if S.PLACE.search(l)]
        show("   time %.2f, placed %.2f ago, restoring %s, bodies %d, nearest to each awake one's place"%(S.number(a[0]),S.number(a[0])-S.number(a[1]),S.value(a[2]),len(ps)),[round(min([((p[0]-x)**2+(p[2]-z)**2)**.5 for p in ps] or [99]),1) for x,z in spots])
