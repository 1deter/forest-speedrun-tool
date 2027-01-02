# T-0700 10: typing in a box (Edit HUD's RENAME, in use name kept by ESC): letters, Down, Up, nothing behind moves
h=P.load_file(e2e.ROOT/"tests"/"rounds"/"47_edit_hud.py","r47h"); hl=h.lib(r); HW=lambda f: hl.hud(r,f); hl.to(r,"list")
n0=HW("_activeCfg.Value"); g.run("call %s"%hl.path(r,hl.HUD+".OpenRename"),"wait 0.4"); S_=lambda: [HW(q) for q in ("_renaming","_renameText","_page","_profileDd.IsOpen")]+h.state(r)+[me(),anyopen()]
s0=S_(); r.shot("ty-1")
for c in ("13","17","22"): r.real("key",0.05,c,.05)
g.run("wait 0.3"); s1=S_()
for c in ("E050","E048"): r.real("key",0.05,c,.05)
g.run("wait 0.3"); s2=S_(); r.shot("ty-2"); K("0e"); s3=S_(); K("01",.6); s4=S_(); r.shot("ty-3")
for a,b_ in zip(("open","r i g","Down Up","BACKSPACE","ESC"),(s0,s1,s2,s3,s4)): show(a,b_)
show("name kept",HW("_activeCfg.Value")==n0); g.run("call "+hl.path(r,hl.HUD+".StopEditing"),"tab close")
