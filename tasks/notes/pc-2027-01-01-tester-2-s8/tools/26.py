BB.clean(r); x=r.shared("replays"); SID="e2e-s8-bend"; out=S.known(r,SID); q=out["bush"][0]; tx,tz=q[0]+4.5,q[2]
def cage(n):
    to=r.folder/"cg.txt"; g.run(BB.probe("Drawn",tx,tz,2.5,to)); c=[l.split("|")[4:7] for l in open(str(to),encoding="utf-8") if "|cage|" in l]; t=[h for h,p in S.nearest(r,"trapTrigger",60)][:1]
    an=[(z.lines or [z.error])[0][-60:] for h in t for z in g.run("get %s GameObject.tag"%h,"get %s trapTrigger.sprung"%h,"get %s trapTrigger.anim.enabled"%h,"get %s Collider.enabled"%h,errors_ok=True)]; show(n,c,an)
far=("tp %.1f %.1f %.1f 270"%(q[0]+40,q[1]+5,q[2]+40),"wait 2")
BB.must(r,"RabbitTrap",tx,tz); cage("0 s"); g.run("wait 1"); cage("1 s"); g.run("wait 4"); cage("5 s"); g.run(*far); cage("away")
mk=S.show(r,SID); cage("paused"); x.leave(r); g.run("wait 0.3"); cage("after ESC at once"); g.run("wait 5"); cage("5 s later")
