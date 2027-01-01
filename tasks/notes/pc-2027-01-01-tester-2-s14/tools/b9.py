def ks(s_): return {k_:s_[k_] for k_ in ("left","mid","right","top","bottom","wh","cut")}
ST=h.HUD+"._settings."; ref=[h.get(r,ST+f) for f in ("_refW.Value","_refH.Value")]; show("reference",ref,"active",h.hud(r,"_activeCfg.Value"))
PG2=("timer","inputs","finish","ShowSpeed")
# as made at 1920x1080: timer to the middle, inputs to the right, the finish screen where it is, the value to the middle
x,y,k=px("timer",0.5,0.3); drag_(x,y,960,y); x,y,k=px("inputs",0.5,0.05); drag_(x,y,1700,y); x,y,k=px("ShowSpeed"); drag_(x,y,960,y)
a={q:ks(sh_(q)) for q in PG2}; h.to(r,"finish"); pic("nine-1920"); show("1920",a)
mine=h.hud(r,"_activeCfg.Value"); h.close(r); SW="call "+h.path(r,h.HUD+".SwitchTo")
g.run(SW+' "Default"',"wait 0.5"); show("now",h.hud(r,"_activeCfg.Value"))
f=e2e.CONFIG/"hud"/(mine+".txt"); show(f.name,[l for l in f.read_text(encoding="utf-8-sig").splitlines() if "Reference" in l])
SR="call %s %%s %%s"%h.path(r,ST+"Ui.SetReference")
try:
    g.run(SR%(1440,1080),"set %s 1440"%h.path(r,ST+"_refW.Value"),"set %s 1080"%h.path(r,ST+"_refH.Value"),"wait 0.3"); r.window(1440,1080); mk=r.mark()
    g.run(SW+' "%s"'%mine,"wait 0.8"); show("1440, reference 1440",{q:ks(sh_(q)) for q in PG2}); h.to(r,"finish"); pic("nine-1440"); h.to(r,"timer"); pic("nine-1440t")
    r.flush(); show([l[22:200] for l in r.said(mk).splitlines() if "HUD profile" in l])
finally:
    h.close(r); g.run(SW+' "Default"',"wait 0.5"); g.run(SR%tuple(ref),"set %s %s"%(h.path(r,ST+"_refW.Value"),ref[0]),"set %s %s"%(h.path(r,ST+"_refH.Value"),ref[1]),"wait 0.3"); r.window(*m.BIG); show("put back",[h.get(r,ST+f) for f in ("_refW.Value","_refH.Value")],h.hud(r,"_activeCfg.Value"))
show(errs(mk),round(time.time()-t0))
