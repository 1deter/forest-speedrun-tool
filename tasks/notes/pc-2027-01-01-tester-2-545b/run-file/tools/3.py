m.typed(r,"open settings keys"); i=find("3-row","Command line"); f=fr("3-row2"); cap=[t[0].ink for t in f.texts() if t[0].text.strip()=="/"]; show(cap)
c=cap[-1]; r.real("click",0.1,int(c[0]+c[2]/2),int(c[1]+c[3]/2)); g.run("wait 0.5"); r.shot("3-listening"); K("43"); r.shot("3-set"); show("row now",[t for t in texts("3-after") if t in("F9","/")]); K("01"); shut()
K("43"); show("F9 opens:",OPEN()); r.shot("3-open"); shut(); K("35"); show("/ opens:",OPEN()); shut()
