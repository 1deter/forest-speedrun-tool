import glob
i=find("c3n","MadeUpRunner"); r.real("click",0.1,int(i[0]+i[2]/2),int(i[1]+i[3]/2)); g.run("wait 0.4"); K("1e",0.3); pic("c3-click"); show("after a click and A",[t for t in texts("c3t") if "MadeUp" in t or "Typed" in t],"edit",S.value(g.run("get %s %s._edit"%(e2e.PLUGIN,g.mod("settings")),errors_ok=True)[0]))
g.run("tab close","wait 0.4"); long_(six.LIVE,2); fs=x.files(r).runs(six.LIVE); show("runs",len(fs)); L__=raw(six.LIVE)[:40]; show("run file",[l for l in L__ if "MadeUp" in l or "Typed" in l][:3]); closeres()
for W_,H_ in ((1366,768),(1024,768)):
    r.window(W_,H_); gen("c3-%d"%W_)
r.window(*m.BIG); end()
