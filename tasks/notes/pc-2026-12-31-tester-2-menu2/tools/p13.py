t0=time.time()
def pclick(word,upto=0):
    fr=m.take(r,"pc",1); at=next(((n[1][0]+n[1][2]/2,n[1][1]+n[1][3]/2) for n in names(fr) if n[0].upper()==word.upper() and n[1][0]<460),None)
    if at: clk2(at)
    return at
pclick(nm); pclick("NEW"); r.real("key",0.3,"1c",0.05); r.g.run("wait 0.4"); show("after NEW",h.hud(r,"_activeCfg.Value"),h.hud(r,"_names.Count"))
new=h.hud(r,"_activeCfg.Value"); at=pclick(new); show(cur()); r.shot("prof2-1")
r.real("key",0.2,"20",0.05); r.g.run("wait 0.3"); r.shot("prof2-2"); r.real("key",0.2,"01",0.06); r.g.run("wait 0.4"); show("ESC",any_(),h.hud(r,"_activeCfg.Value"))
pclick(new); r.g.run("wait 0.2"); show("Default clicked",pclick("Default"),h.hud(r,"_activeCfg.Value")); r.shot("prof2-3")
r.g.run("call "+h.path(r,h.HUD+".StopEditing"),"tab close","wait 0.4")
o=P.load_file(e2e.ROOT/"tests"/"rounds"/"41_game_options.py","r41h"); up=None
for size in ((1024,768),(1280,720)):
    r.window(*size); o.open_options(r); 
    for pg in o.TABS:
        if up: break
        o.turn(r,pg); n=o.names(r)
        for nn,i in list(n.items()):
            try: o.open_list(r,i)
            except P.NotRead: continue
            sd=o.of(r,"_dd._coverSide"); 
            if sd!="0": show(size,pg,nn,"side",sd,"count",o.of(r,"_dd._pick.Count"))
            if sd=="1": up=(size,pg,nn,i); r.shot("up-0")
            r.g.run("call static:ForestOverlay.Core.Dropdown CloseAll","wait 0.2")
            if up or time.time()-t0>110: break
    if up: break
show("up",up,"s",round(time.time()-t0))
