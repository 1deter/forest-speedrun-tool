import json,sys,re,collections,statistics as st,random
def site(o):
    m=re.search(r"site=(\d+)",o.get("control") or o.get("planecrash") or ""); return int(m.group(1)) if m else None
def rows(cache,side=None,path="P12a"):
    out=[]
    for o in json.load(open(cache)):
        if o.get("path")!=path or (side and o.get("dir")!=side) or "control+5" not in o: continue
        h=o["control+5"]; p=h.get("player") or {}
        pos=p.get("position") or p.get("pos") or {}
        out.append({"site":site(o),"n":h["n"],"trees":h.get("trees"),"slots":(h.get("greebles") or {}).get("slots"),"pos":pos,"file":o["file"],"skip":(h.get("ctrl") or {}).get("skipInitialDelay"),"player":p})
    return out
if __name__=="__main__":
    V=rows("r5.json","vanilla")+(rows("new.json","vanilla") if len(sys.argv)>1 else [])
    T=rows("new.json","tool") if len(sys.argv)>1 else rows("r5.json","tool")
    print("skipInitialDelay values:",collections.Counter(str(r["skip"]) for r in V+T))
    print("player keys:",list((V[0]["player"] or {}).keys())[:12])
    tot=[]
    for s in range(12):
        v=[r for r in V if r["site"]==s]; t=[r for r in T if r["site"]==s]
        if not v or not t: 
            print("site %2d V n %d T n %d"%(s,len(v),len(t))); continue
        mv=st.mean(r["n"] for r in v); mt=st.mean(r["n"] for r in t)
        tot.append((s,[r["n"] for r in v],[r["n"] for r in t]))
        print("site %2d  V n %2d mean %.2f %s | T n %2d mean %.2f %s | T-V %+.2f | trees V %s T %s | slots V %s T %s"%(s,len(v),mv,sorted(r["n"] for r in v),len(t),mt,sorted(r["n"] for r in t),mt-mv,
              sorted(set(r["trees"] for r in v)),sorted(set(r["trees"] for r in t)),sorted(set(r["slots"] for r in v)),sorted(set(r["slots"] for r in t))))
    if tot:
        obs=st.mean(st.mean(t)-st.mean(v) for s,v,t in tot)
        random.seed(1); N=20000; ge=0
        for _ in range(N):
            d=[]
            for s,v,t in tot:
                a=v+t; random.shuffle(a); d.append(st.mean(a[len(v):])-st.mean(a[:len(v)]))
            if abs(st.mean(d))>=abs(obs)-1e-12: ge+=1
        print("blocked by site: mean over sites of (T - V) = %+.3f, permutation p (two-sided, %d shuffles) = %.3f; sites T>V %d, T<V %d, equal %d"%(obs,N,ge/N,sum(1 for s,v,t in tot if st.mean(t)>st.mean(v)),sum(1 for s,v,t in tot if st.mean(t)<st.mean(v)),sum(1 for s,v,t in tot if st.mean(t)==st.mean(v))))
