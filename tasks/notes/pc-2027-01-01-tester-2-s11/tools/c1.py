t0=time.time(); mk=r.mark(); n=w17.NAMES[w17.LONG]; w17.online(r); i=find("c1a",n[:20],part=True); r.real("click",0.2,int(i[0]+40),int(i[1]+i[3]/2)); g.run("wait 2")
clk("c1b","DOWNLOAD"); r.until("copy",lambda: xf.in_list(r,w17.LONG),30); g.run("wait 1"); show("copy",xf.in_list(r,w17.LONG)); clk("c1c","LOCAL"); show("LOCAL has it:",[t for t in texts("c1d") if t.startswith(n[:12])]); show("page",p.field(r,"_page"),"sel",p.field(r,"_selected.Id"))
p.show(r,six.FIVE); pic("c1e"); show("page",p.field(r,"_page"),"sel",p.field(r,"_selected.Id")); g.run("tab close")
show("spot says",L.do(r,"spot "+n,1,2.5)); pic("c1f"); K("3c",1.5); pic("c1g"); show("page",p.field(r,"_page"),"on",p.field(r,"_onId"),"sel",p.field(r,"_selected.Id")); words("c1h"); show("errs",errs(mk),round(time.time()-t0))
