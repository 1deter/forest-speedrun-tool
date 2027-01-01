v=g.get(e2e.PLUGIN,g.mod("upload")+"._token.Value"); show("site token","empty" if not (v or "").strip('"') else "set"); show("practice module",g.run("get %s %s"%(e2e.PLUGIN,"OverlayPlugin._host._modules[practice]"),errors_ok=True)[0].error)
L.open_line(r); L.put(r,"bind "); show("free",L.rows(r,60)); L.close(r)
m.typed(r,"open settings keys"); f=fr("1-row"); c=[t[0].ink for t in f.texts() if t[0].text.strip()=="/"][-1]; r.real("click",0.1,int(c[0]+c[2]/2),int(c[1]+c[3]/2)); g.run("wait 0.5"); K("43"); show("row",[t for t in texts("1-after") if t in("F9","/")]); K("01"); shut()
ent("bind x open settings"); show(L.state(r)["said"]); shut(); show(CF, CF.exists() and CF.read_text("utf-8-sig"))
