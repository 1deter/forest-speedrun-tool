x=r.shared("replays"); S_=r.shared("side_by_side"); B=r.shared("buildings"); R36=r.shared("36_building_run"); x.leave(r); SP="e2e-hand-545d"; KS=("Wall","Floor","Stairs"); PL=R36.PLOTS[:3]
show("compare to",g.get(e2e.PLUGIN,g.mod("practicerun")+"._replayBuildingsCfg.Value")); out=S_.film(r,SP,[(1.5 if i==0 else 0,R36.up(a,p_),None) for i,(a,p_) in enumerate(zip(KS,PL))]+[(0,("wait 0.5",),"end")],state={"hands":True}); show({a:(v if isinstance(v,(int,float,str)) else round(v.get("t",0),1) if isinstance(v,dict) and "t" in v else v) for a,v in out["at"].items()} ,out.get("wrong"),out["said"])
k=r.mark(); f=x.first(r); g.run("release all","tab close","restart "+SP,timeout=300); r.until("first move",lambda: f.holding(g),60); g.run("wait 1","axis Vertical 1 0.3","wait 0.6"); show("t",S_.number(g.run(S_.elapsed(r))[0]))
r.keep51=(SP,KS,PL)
for t,(a,p_) in ((0,("start",PL[0])),): g.run(*B.look_at(*p_,back=12)); pic("51-empty")
end=max((v if isinstance(v,(int,float)) else 0) for v in out["at"].values()) if out["at"] else 30
g.run("wait 25",timeout=60)
for a,p_ in zip(KS,PL): g.run(*B.look_at(*p_,back=9)); g.run("wait 1"); pic("51-"+a)
show([l.split("] ",1)[-1][:200] for l in r.said(k).splitlines() if "uilding" in l and "Bridge" not in l][:8],errs(k))
