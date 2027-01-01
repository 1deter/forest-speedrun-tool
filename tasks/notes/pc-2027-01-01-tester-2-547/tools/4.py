# the cannibal's parts: which object is the root, which the body, the bone's path (only looked at)
RR=r.shared("run_report"); r.cheats(GodMode=True,NoEnemies=False); RR.spawn(r,"male",-6); g.run("wait 2")
rt=S.nearest(r,"mutantTypeSetup",40)[:2]; ai=S.nearest(r,"mutantAI",40)[:2]; show("roots",rt,"ai",ai)
if ai:
    h=ai[0][0]
    for l in ("get %s GameObject.name"%h,"get %s Transform.localPosition"%h,"get %s Transform.parent.name"%h,"get %s Transform.parent.position"%h,"get %s Animator.avatar"%h,"call %s Transform.Find char_Hips"%h,"get %s Transform"%h): b(l)
    b("find Hips 40 max=6"); b("find hips 40 max=6"); b("find pelvis 40 max=6")
if rt: b("get %s GameObject.name"%rt[0][0])
r.cheats(GodMode=True,NoEnemies=True); g.run("wait 1")
