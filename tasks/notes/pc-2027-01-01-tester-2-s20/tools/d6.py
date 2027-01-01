t0=time.time(); mk=r.mark(); h=r.shared("47_edit_hud"); hl=h.lib(r); act=lambda: hl.hud(r,"_activeCfg.Value"); N=lambda: [S.value(q) for q in g.run(*["get %s"%hl.path(r,hl.HUD+"._names[%d]"%i) for i in range(4)],errors_ok=True) if not q.error]
first=act(); r.undo("call "+hl.path(r,hl.HUD+".StopEditing"),"tab close"); hl.to(r,"list")
def open_():
    if hl.hud(r,"_profileDd.IsOpen")!="True": hl.click(r,m.take(r,"p0",1),act())
open_(); hl.click(r,m.take(r,"p1",1),"NEW",wait=0.6); made=act(); show("made",made,N(),"renaming",hl.hud(r,"_renaming"))
for c in ("0e",)*14: r.real("key",0.03,c,0.03)
for c in ("20","12","21","1e","16","26","14"): r.real("key",0.05,c,0.04)
g.run("wait 0.2"); r.shot("p2"); K("1c",0.5); r.shot("p3"); show("after ENTER",act(),N(),"renaming",hl.hud(r,"_renaming")); show(texts("p4"))
s_=Image.new("RGB",(1446,405),"white")
for k,n in enumerate(("p2","p3")): s_.paste(Image.open(r.folder/(n+".png")).convert("RGB").resize((720,405),Image.LANCZOS),(k*726,0))
s_.save(str(r.folder/"rename.jpg"),quality=85); show(errs(mk),round(time.time()-t0))
