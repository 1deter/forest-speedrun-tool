t0=time.time(); mk=r.mark(); n=w17.NAMES[w17.LONG]
i=find("e1","Aa filler 30") or find("e1x","Aa filler 29"); r.real("click",0.2,int(i[0]+40),int(i[1]+i[3]/2)); g.run("wait 1")
i=find("e2","Find"); r.real("click",0.2,int(i[0]+20),int(i[1]+i[3]/2)); g.run("wait 0.4")
for c in ("21","17","26"): K(c,0.3)
pic("e3"); show("filter",p.field(r,"_filter")); onpage("typed")
K("01",0.5) if p.field(r,"_filter")=="" else None
show("spot says",L.do(r,"spot "+n,1,2.5)); g.run("wait 1"); 
if p.field(r,"_page") and not r.g.run("get static:ForestOverlay.Core.Dropdown AnyOpen")[0].error: pass
K("3c",1.2); pic("e4"); onpage("after 2"); show("filter now",repr(p.field(r,"_filter"))); f=find("e5",n[:20],part=True,last=False); show("row",f)
# the map's way in (its page is not on the tabs): its own call, from LOCAL
p.show(r,six.FIVE); onpage("local"); h=p.handle(r,"_selected")
g.run("select "+w17.LONG,"wait 0.5"); onpage("bridge select"); pic("e6")
show("errs",errs(mk),round(time.time()-t0))
