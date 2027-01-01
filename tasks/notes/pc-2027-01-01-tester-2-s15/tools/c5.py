i=find("c5x","×",last=False); r.real("click",0.1,int(i[0]+i[2]/2),int(i[1]+i[3]/2)); g.run("wait 0.7"); show("after the x",vg("_shapesHidden")); clk("c5-clear","CLEAR ALL"); show("after CLEAR ALL",vg("_shapesHidden"),repr(vg("_excludeText")))
pic("c5-none"); r.set("debugview","_radius","30"); K("01",0.8); show("filter",vg("_filterMode"),"cam",vg("_freeCamOn")); pic("c5-esc"); end()
