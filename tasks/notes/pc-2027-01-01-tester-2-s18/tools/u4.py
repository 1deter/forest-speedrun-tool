mk=r.mark(); b("get static:ForestOverlay.Data.PracticeMock ShowMore"); p.show(r,six.ONE); clk("u4-edit","EDIT",last=False)
i=find("u4-cmp","LAST"); r.real("click",0.1,int(i[0]+i[2]/2),int(i[1]+i[3]/2)); g.run("wait 0.5"); pic("u4-open"); show("open",anyopen())
K("50",0.4); pic("u4-down"); K("1c",0.5); pic("u4-enter"); show("open",anyopen(),"now",texts("u4t")[-22:-14]); show(r.said(mk)[-500:])
