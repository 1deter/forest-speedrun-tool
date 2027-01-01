# T-2195 step 7 with a free key (F1); then the downloaded copy on both pages, as the mouse finds it
n=w17.NAMES[w17.LONG]; m2=r.mark(); K("3b",1.2); show("F1",[l[22:220] for l in r.said(m2).splitlines() if re.search("ommand|ine only|removespot|BOUND",l)][-4:]); r.shot("h1"); show("here",xf.in_list(r,w17.LONG)); show("unbind",L.do(r,"unbind f1"))
w17.online(r); i=find("h2",n[:20],part=True); show("list row",i)
show("state",[(f_,p.field(r,f_)) for f_ in ("_selected.Id","_onSel","_onPick","_onBuiltId")])
r.real("click",0.2,int(i[0]+40),int(i[1]+i[3]/2)); g.run("wait 2.5"); words("h3"); r.shot("h3")
