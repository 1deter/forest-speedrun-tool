r.window(1440,1080); h.to(r,"ShowSpeed"); g.run("call %s 0"%h.path(r,h.HUD+".SetPlaceTo"),"wait 0.3"); h.to(r,"values"); show("column",rect("values")); i=find("b6c","speed",part=True,last=False); pic("b6c")
show([(t[0].text,[round(v) for v in t[0].ink]) for t in fr("b6d").texts() if t[0].ink[1]<140])
