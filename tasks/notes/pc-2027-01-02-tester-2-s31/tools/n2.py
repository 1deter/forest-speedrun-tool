# five own stones: by place, not by handle; 1) 12 s with no WATCH, 2) a WATCH of a spot without a start state, 3) one with
def near_(): return sorted((h,l) for h,l in ((h,tuple(round(v,1) for v in a)) for h,a in S.nearest(r,"PickUp",14)))
def drop5():
    had={h for h,_ in near_()}; g.run(*["call %s Inventory.FakeDrop 53 null"%LP,"wait 0.7"]*5); g.run("wait 1"); return [z for z in near_() if z[0] not in had]
def left(D): n=near_(); hs={h for h,_ in n}; return "by handle %d, by place %d"%(sum(z[0] in hs for z in D),sum(any(math.dist(z[1],p)<.6 for _,p in n) for z in D))
b.clean(r); S3="e2e-s31-bare%s"%time.strftime("%M%S"); S.film(r,S3,[(1.0,("wait 0.5",),None)]); g.run("release all","tp %.2f %.2f %.2f 270"%(LAND[0],LAND[1]+.3,LAND[2]),"wait 1"); D5=drop5(); show("dropped",D5); g.run("wait 1"); show("no WATCH:",left(D5))
for s_ in (S1,S3):
    mk=S.show(r,s_); show(s_,"in the replay:",left(D5)); g.run("wait 2"); x.leave(r); g.run("wait 1.5"); show(s_,"after ESC:",left(D5),me(),[re.sub(r".*(removed \d+ item[^)]*\)?).*",r"\1",l)[:200] for l in r.said(mk).splitlines() if "removed" in l and "own game" in l])
    if "by place 0" in left(D5): D5=drop5(); show("dropped again",len(D5))
