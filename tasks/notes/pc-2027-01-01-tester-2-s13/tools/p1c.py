t0=time.time(); g.run(*sb.stand(r,8.0)); g.run("wait 2.5"); e0=11.91
def key(c,h=0.06):
    if u.GetForegroundWindow()!=hw: SI.bring_to_front()
    SI.key(c,False); time.sleep(h); SI.key(c,True)
def go10(act,tag):
    """the jump, and at the first x10 reading `act`"""
    g.run("set %s._clock.T %.3f"%(RU,e0+10),"set %s._camSnap true"%RU); end=time.time()+8; seen=[]
    while time.time()<end:
        v=float(g.get(TM,"timeScale")); seen.append(v)
        if v>=10: break
    act(); g.run("wait 0.05",errors_ok=True); o=[]
    for i in range(6): o.append(md()); time.sleep(0.15)
    show(tag,"reached x10",seen[-1]>=10,"after: [max,fixed,scale]",o,"replay on",x.on(r),"T",x.get(r,"_clock.T"),"paused",x.get(r,"_clock.Paused"),"menu",x.paused_menu(r))
SI.bring_to_front(); time.sleep(0.3)
# step 5 pause menu during x10
go10(lambda: g.run("call static:TheForest.Utils.LocalPlayer Inventory.TogglePauseMenu"),"MENU"); sh("m-open")
g.run("call static:ForestOverlay.Game.MenuClose IfOpen","wait 0.8"); show("closed: menu",x.paused_menu(r),md()); time.sleep(1.5); show(st()); sh("m-closed")
# SPACE during x10
g.run(*sb.stand(r,8.0)); g.run("wait 2.5")
go10(lambda: key(0x39),"SPACE"); time.sleep(0.5); a=st(); q=time.time(); time.sleep(1.5); c=st(); show("plays",a,c,"game/real",round((float(c["time"])-float(a["time"]))/(time.time()-q),2))
sh("sp"); key(0x39); time.sleep(0.5); show("paused again",x.get(r,"_clock.Paused"))
# step 6: SPACE once it stands, sound starts counted
PR="call static:ForestOverlay.Game.SoundProbe "
g.run(*sb.stand(r,8.0)); g.run("wait 2.5",PR+"Begin"); jump(e0+10)
n="\n".join(g.run(PR+"Report")[0].lines); show("STARTS in the jump:",n[:900])
g.run(PR+"Begin","wait 0.1"); key(0x39); g.run("wait 1.0"); n="\n".join(g.run(PR+"Report",PR+"End")[0].lines); show("STARTS in 1 s after SPACE:",n[:900]); show(st())
key(0x39); time.sleep(0.4); show("took",round(time.time()-t0))
