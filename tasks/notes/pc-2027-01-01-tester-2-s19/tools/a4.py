for k in range(6):
    f=fr("a4-%d"%k); t=[(t_[0].text.strip(),[round(v) for v in t_[0].ink]) for t_ in f.texts() if t_[0].text.strip()]
    j=[i for i,v in enumerate(t) if v[0]=="FLY" or v[0].startswith("FREECAM")]
    n=[v for v in t if re.search("shape|filter|FLY",v[0],re.I)]
    if n and len(n)>=4: break
    r.real("wheel",0.1,5,-120,0.03) if False else None
    r.real("hover",0.05,1100,600); r.real("wheel",0.1,4,-120,0.03); g.run("wait 0.4")
show(k,n,t[-26:]); pic("a4-fly"); end()
