# why no unfinished floor / roof: what stands right after the placing, and the wall's mark
def fnd(*n): return [l.strip()[:75] for a in n for l in g.run("find %s"%a,errors_ok=True)[0].lines if l.strip().startswith("#")][:5]
for k in ("Floor","Roof"):
    b.clean(r); X,Z,hf,w=KN[k]; k0=r.mark(); show(k,ln(P_("Stand",X,Z-4,0),"wait 0.5",P_("Make",k),"wait 0.5",P_("Aim",X,Z,hf),"wait 0.2",GH)); q=ln(P_("Place"),"find Ghost_Ex_%s"%k,"find Ex_%sBuilt"%k,"type Craft_Structure 60 max=6","wait .2","find Ghost_Ex_%s"%k,"find Ex_%sBuilt"%k,"wait 2","find Ghost_Ex_%s"%k,"find Ex_%sBuilt"%k); [show("  ",v[-150:]) for v in q if v]
    show(k,errs(k0)[:4],[v.strip()[:110] for h in fnd("Ghost_Ex_%s"%k,"Ex_%sBuilt"%k)[:1] for v in g.run("fields %s %sArchitect"%(h.split()[0],k),errors_ok=True)[0].lines if re.search("initial|wasPl|wasBuilt|logs|craft|Need|Support",v,re.I)][:12])
b.clean(r); g.run(P_("Stand",660,-716,0),"wait 0.5",P_("Make","WallEx"),"wait 0.5",P_("Aim",660,-712,3),"wait 0.2",P_("Place"),"wait 1"); hh=fnd("Ghost_Ex_WallChunkH"); show(hh,[ln("get %s WallChunkArchitect._initialized"%h.split()[0]) for h in hh])
