t0=time.time(); e0=11.91
def key(c,h=0.06):
    if u.GetForegroundWindow()!=hw: SI.bring_to_front()
    SI.key(c,False); time.sleep(h); SI.key(c,True)
# step 3: to 2 s after the entry, by a jump, and by playing there
g.run(*sb.stand(r,8.0)); g.run("wait 2.5"); jump(e0+2); sh("j2"); time.sleep(1); show("jumped",lum("j2"))
g.run(*sb.stand(r,9.0)); g.run("wait 2.5"); g.run(TOG); 
while float(x.get(r,"_clock.T"))<e0+1.93: time.sleep(0.01)
g.run(TOG); g.run("wait 1"); T2=float(st()["T"]); sh("p2"); time.sleep(2); sh("p2b")
# the jump again to exactly where the played one stopped
g.run(*sb.stand(r,8.0)); g.run("wait 2.5"); jump(T2); sh("j2x"); show("jump",lum("j2x"),"played",lum("p2"),"diff",diff("j2x","p2"))
# step 4 ESC during x10
mk=r.mark(); g.run(*sb.stand(r,8.0)); g.run("wait 2.5"); g.run("set %s._clock.T %.3f"%(RU,e0+10),"set %s._camSnap true"%RU); end=time.time()+8; v=0
while time.time()<end and v<10: v=float(g.get(TM,"timeScale"))
key(1); g.run("wait 0.2",errors_ok=True); show("ESC at scale",v,"after [max,fixed,scale]",md(),"replay on",x.on(r),"menu",x.paused_menu(r)); time.sleep(3); show("3 s later",md(),"in cave",d.in_cave(r)); pic("after-esc"); r.unwind(); show(errs(mk)[:4],round(time.time()-t0))
