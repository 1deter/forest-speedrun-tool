mk=r.mark(); r.undo("set static:ForestOverlay.Data.PracticeMock ShowMore false"); b("set static:ForestOverlay.Data.PracticeMock ShowMore true"); g.run("wait 0.5"); show(texts("u5t")[-28:])
if clk("u5-more","MORE"):
    r.real("hover",0.1,800,700); i=find("u5-cave","Cave"); show(i)
    if i:
        r.real("click",0.1,int(i[0]+350),int(i[1]+i[3]/2)); g.run("wait 0.5"); pic("u5-open"); show("open",anyopen()); r.real("wheel",0.1,1,-120,0.1); g.run("wait 0.3"); pic("u5-wheel"); K("21",0.3); pic("u5-f"); K("0e",0.3); K("50",0.3); K("1c",0.4); pic("u5-pick"); show([l for l in r.said(mk).splitlines() if "cave" in l.lower()][-3:])
