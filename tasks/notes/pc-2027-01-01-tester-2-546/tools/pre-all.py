def around(tag,metres=14):
    """every pickup and every drawn mesh round the camp, by name and place"""
    o={}
    for K in ("PickUp","MeshRenderer","SkinnedMeshRenderer"):
        for l in g.run("type %s %d max=1500"%(K,metres),timeout=90,errors_ok=True)[0].lines:
            a=s.PLACE.search(l)
            if not a or "player" in l.lower(): continue
            n=re.sub(r"^\s*#-?\d+\s*","",l); n=re.sub(r"\(Clone\)\d*","",n).split("(")[0].strip()[-45:]; p=tuple(round(float(v),1) for v in a.groups()); o.setdefault((K,n,p),0); o[(K,n,p)]+=1
    show(tag,len(o),"things"); return o
def near(k,o,d_=0.35): return any(k[0]==q[0] and k[1]==q[1] and e2e.dist(k[2],q[2])<d_ for q in o)
def differ(a,b_):
    show("  only before:",sorted(k for k in a if not near(k,b_))[:25]); show("  only after:",sorted(k for k in b_ if not near(k,a))[:25])
SPOT=(-13.9,253.0,-1672.4)
def stand_there(): g.run("release all","tp %.2f %.2f %.2f 270"%SPOT,"wait 3",*s.tilt(62)); g.run("wait 0.5")
