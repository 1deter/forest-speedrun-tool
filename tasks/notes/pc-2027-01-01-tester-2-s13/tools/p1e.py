t0=time.time(); e0=11.91
def key(c,h=0.06):
    if u.GetForegroundWindow()!=hw: SI.bring_to_front()
    SI.key(c,False); time.sleep(h); SI.key(c,True)
# step 3: to 2 s after the entry, by a jump, and by playing there
# step 4 ESC during x10
mk=r.mark(); g.run(*sb.stand(r,8.0)); g.run("wait 2.5"); g.run("set %s._clock.T %.3f"%(RU,e0+10),"set %s._camSnap true"%RU); end=time.time()+8; v=0
while time.time()<end and v<10: v=float(g.get(TM,"timeScale"))
key(1); g.run("wait 0.2",errors_ok=True); show("ESC at scale",v,"after [max,fixed,scale]",md(),"replay on",x.on(r),"menu",x.paused_menu(r)); time.sleep(3); show("3 s later",md(),"in cave",d.in_cave(r)); pic("after-esc"); r.unwind(); show(errs(mk)[:4],round(time.time()-t0))
