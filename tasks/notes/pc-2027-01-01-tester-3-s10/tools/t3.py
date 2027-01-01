# T-2195 step 10: DOWNLOAD by the mouse; step 7: a key bound to removespot; step 10: REMOVE by the mouse
mk=r.mark(); w17.online(r); w17.pick(r,w17.LONG); clk("e1","DOWNLOAD"); show("box",p.box(r))
r.until("copy",lambda:xf.in_list(r,w17.LONG),20); g.run("wait 1"); words("e2"); r.shot("e2"); show("here",xf.in_list(r,w17.LONG)); g.run("tab close","wait 0.4")
n=w17.NAMES[w17.LONG]; show("bind",L.do(r,"bind f6 removespot "+n)); m2=r.mark(); L.close(r); K("40",1.0); show("F6",[l[22:220] for l in r.said(m2).splitlines() if "Bridge #" not in l][-6:]); r.shot("e3"); show("here",xf.in_list(r,w17.LONG)); show("errs",errs(mk))
