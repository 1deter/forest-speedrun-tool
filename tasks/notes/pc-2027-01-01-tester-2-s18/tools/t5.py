o4=r.shared("41_game_options"); PM=o4.PAUSE_MENU; TG="call static:TheForest.Utils.LocalPlayer Inventory.TogglePauseMenu"
def burst(tag,line,n=6):
    show(tag,[q.error for q in g.run(line,*sum([["shot e2e-"+tag+str(i),"wait 0.04"] for i in range(n)],[]),errors_ok=True,timeout=60) if q.error]); time.sleep(1)
    for i in range(n):
        q=e2e.BRIDGE/("e2e-%s%d.png"%(tag,i)); (r.folder/("%s%d.png"%(tag,i))).write_bytes(q.read_bytes()); q.unlink()
six.place(r,six.LIVE); g.run("wait 1"); g.run(TG,"wait 1")
burst("t5in",'call "%sPanel - Main/Button - Options" GameObject.SendMessage OnClick'%PM); g.run("wait 1"); o4.turn(r,"gameplay")
burst("t5out",'call "%sIcons/Button - Back" GameObject.SendMessage OnClick'%(o4.root(r)+o4.PAGES)); g.run("wait 1"); burst("t5close",TG,3); g.run("wait 0.5"); show("menu open",x.paused_menu(r))
