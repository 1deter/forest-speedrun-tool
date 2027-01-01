mk=r.mark(); od=lambda: (S.value(g.run("get %s %s._onDeathDd.IsOpen"%(e2e.PLUGIN,g.mod("deaths")),errors_ok=True)[0]),S.value(g.run("get %s %s._onDeathDd._pick.Query"%(e2e.PLUGIN,g.mod("deaths")),errors_ok=True)[0]),S.value(g.run("get %s %s._onDeathDd._pick.Count"%(e2e.PLUGIN,g.mod("deaths")),errors_ok=True)[0]))
show(clk("c2o","DEFAULT"),od()); K("2f",0.6); show("v typed",od()); r.shot("c2v"); K("01",0.7); show("ESC",od(),"window",G("mainwindow","PanelOpen"),"pick",G("deaths","_choiceCfg.Value")); r.shot("c2e")
s_=Image.new("RGB",(3*606,400),"white")
for k,n in enumerate(("c2o","c2v","c2e")):
    q=Image.open(r.folder/(n+".png")).convert("RGB"); W,H=q.size; s_.paste(q.crop((60,80,1260,880)).resize((600,400),Image.LANCZOS),(k*606,0))
s_.save(str(r.folder/"ondeath.jpg"),quality=85); show(errs(mk))
