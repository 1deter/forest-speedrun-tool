o4=r.shared("41_game_options"); mk=r.mark(); PM=o4.PAUSE_MENU; TG="call static:TheForest.Utils.LocalPlayer Inventory.TogglePauseMenu"
def burst(tag,line,n=7):
    g.run(line,*sum([["screenshot %s%d"%(tag,i),"wait 0.03"] for i in range(n)],[]),errors_ok=True,timeout=60)
six.place(r,six.LIVE); g.run("wait 1"); g.run(TG,"wait 1")
burst("t4in",'call "%sPanel - Main/Button - Options" GameObject.SendMessage OnClick'%PM)
g.run("wait 1"); o4.turn(r,"gameplay")
burst("t4out",'call "%sIcons/Button - Back" GameObject.SendMessage OnClick'%(o4.root(r)+o4.PAGES)); g.run("wait 1"); burst("t4close",TG); g.run("wait 1")
x.watch(r,six.LIVE); g.run("wait 1.5"); S.hold(r); g.run(*S.stand(r,0.6)); g.run("wait 0.5"); pic("t4-rep"); g.run(TG,"wait 1"); pic("t4-rep-menu"); g.run(TG,"wait 0.4"); pic("t4-rep-back"); show("on",x.on(r)); x.leave(r); pic("t4-left"); show(errs(mk))
