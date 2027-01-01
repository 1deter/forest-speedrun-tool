on=lambda: G("debugview","_brightOn"); mk=r.mark(); L.do(r,"rebind fullbright n")
p.show(r,six.ONE); clk("v4-edit","EDIT",last=False); i=find("v4-c","AVERAGE"); r.real("click",0.1,int(i[0]+10),int(i[1]+i[3]/2)); g.run("wait 0.5"); K("3c",0.7); a=on(); show("any",anyopen(),"bright",a); K("31",0.5); show("N in play after F2 with a list open:",on(),"any",anyopen()); 
if on()!=a: K("31",0.5)
show("back",on(),"held",G("practicerun","_cmpDd._pick.Query")); L.do(r,"rebind fullbright default"); show(errs(mk))
