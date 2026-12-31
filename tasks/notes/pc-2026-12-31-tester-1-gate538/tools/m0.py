def bodyat(had): return [(k,pos(k)) for k in dumm(had)]
def spy(tag,at):
    """free cam: from the player's place, and over the place"""
    s.view(r,"Free"); g.run(CAM%(P1[0]+2,P1[1]+2.2,P1[2],25,270),"wait 0.3"); pic(tag+"-far")
    if at: g.run(CAM%(at[0]+3,at[1]+3.2,at[2],45,270),"wait 0.3"); pic(tag+"-over")
def dying(tag,sid,hp,stay,fall,leave_at=None):
    look(15); r.cheats(GodMode=True,NoEnemies=False); had=set(roots()); h,_=male(6); m=r.mark(); pretype(sid); t0=time.time(); at=pos(h)
    g.run("set %s EnemyHealth.douseMult 2"%h,"set %s EnemyHealth.Health %d"%(h,hp),"call %s EnemyHealth.Burn"%h)
    if fall:
        r.until("it falls",lambda:float(re.search(r"= (-?[\d.]+)",(rd("get %s EnemyHealth.Health"%h)[0]+" = 99")).group(1))<=0,15); t0=time.time(); time.sleep(.6); at=pos(h); pic(tag+"-live")
    else: g.run("wait 0.5"); pic(tag+"-live")
    en=[e[0] for e in enemies()]; g.run("call %s %s.Enter false"%(e2e.PLUGIN,LINE)); r.until("replay on",lambda:x.on(r),30); t1=time.time(); show(tag,"WATCH on %.1f s after the %s"%(t1-t0,"fall" if fall else "light"),"in the living list",h in en,"at",at)
    for w in stay:
        while time.time()-t1<w: time.sleep(.03)
        pic("%s-%g"%(tag,w)); b=bodyat(had); show("+%.1f T"%(time.time()-t1),x.get(r,"_clock.T"),"bodies",b)
        if w==stay[-1]: spy(tag,b[0][1] if b else at if isinstance(at,tuple) else None)
    if leave_at:
        while time.time()-t1<leave_at: time.sleep(.03)
    x.leave(r); t2=time.time(); r.cheats(NoEnemies=True)
    if fall: 
        try: r.until("its body",lambda:dumm(had),12)
        except Exception as e: show("NO BODY",e)
    b=bodyat(had); show("left at +%.1f"%(t2-t1),"body",b,"%.1f after leaving"%(time.time()-t2)); 
    if b: view_from(b[0][1]); pic(tag+"-after")
    show("LOG",*["\n  "+l for l in seen(m)]); return b
