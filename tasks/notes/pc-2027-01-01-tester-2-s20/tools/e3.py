t0=time.time(); mk=r.mark(); tid=[i for i in ids_ if xf.in_list(r,i)][0]
p.show(r,tid,p.EDIT); show("name",p.field(r,"_selected.Name")); c=m.take(r,"f0",1); nx=[t[0].ink for t in c.texts() if t[0].text.strip()=="Twin"]; show(nx)
i=max(nx,key=lambda v:v[0]); r.real("click",0.1,int(i[0]+i[2]-2),int(i[1]+i[3]/2)); g.run("wait 0.4"); r.shot("f1")
for k in ("2d","15"): r.real("key",0.05,k,0.04)
g.run("wait 0.3"); r.shot("f2"); K("1c",0.6); show("name",p.field(r,"_selected.Name"),"id",p.field(r,"_selected.Id")); r.shot("f3")
# SAVE HERE over times, its yes
g.run("tab close","tp %.1f %.1f %.1f 90"%(f.X+14,f.ground(g,f.X+14,f.Z)+1,f.Z),"wait 1"); p.show(r,w17.MINE,p.EDIT); sp=lambda:[S.value(g.run("get %s %s._selected.%s"%(e2e.PLUGIN,g.mod("practice"),q))[0]) for q in ("SpawnPosition","StartState")]; show("before",sp(),"runs",len(xf.runs(w17.MINE)))
clk("h1","SAVE HERE"); show("box",p.box(r)); words("h1w"); r.shot("h2")
s_=Image.new("RGB",(1446,811),"white")
for k,n in enumerate(("f1","f2","f3","h2")): s_.paste(Image.open(r.folder/(n+".png")).convert("RGB").resize((720,405),Image.LANCZOS),(k%2*726,k//2*406))
s_.save(str(r.folder/"name.jpg"),quality=85); show(errs(mk),round(time.time()-t0))
