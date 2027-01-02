# T-2199 8: RESET ALL KEYS' question; Edit HUD's RESET. First how they look
K_=lambda c,w_=.5: (r.real("key",0,c,.06),g.run("wait %g"%w_))
m.typed(r,"open settings keys"); f=fr("keys"); T_=lambda n: [t[0].text for t in fr(n).texts()]
show([t[0].text for t in f.texts() if "RESET" in t[0].text.upper()]); i=find("keys2","RESET ALL KEYS"); show(i)
if i: r.real("click",0.1,int(i[0]+i[2]/2),int(i[1]+i[3]/2)); g.run("wait 0.4"); show(T_("rq")[-10:]); r.shot("rq-1")
K_("01"); show("ESC: panel",G("mainwindow","PanelOpen")); r.shot("rq-2")
