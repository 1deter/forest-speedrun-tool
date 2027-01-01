K("0f",0.6); show("panel",vg("_panel")); words("c4w"); pic("c4-panel"); i=find("c4d","Draw distance"); j=find("c4m","30 m")
r.real("click",0.1,int(j[0]+j[2]/2),int(j[1]+j[3]/2)); g.run("wait 0.3"); [K(c,0.12) for c in ("0e","0e","0e","0e","03","0b","1c")]; g.run("wait 0.8"); show("radius",vg("_radius")); pic("c4-typed")
h0=vg("_shapesHidden"); mk3=r.mark(); clk("c4-hide","HIDE",last=False); g.run("wait 0.6"); show("hidden",h0,"->",vg("_shapesHidden"),[l[:160] for l in r.said(mk3).splitlines() if "filter" in l]); words("c4x"); pic("c4-hid"); end()
