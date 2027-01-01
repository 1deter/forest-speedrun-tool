# the cannibal's parts, waited for
RR=r.shared("run_report"); CK=r.shared("05_clock_start"); r.cheats(GodMode=True,NoEnemies=False); g.run(*BB.look_at(636,-711,back=5)); RR.spawn(r,"male",-4)
end=time.time()+25; ai=[]
while time.time()<end and not ai: g.run("wait 0.5"); ai=S.nearest(r,"mutantAI",60)[:2]
show("ai",ai,"roots",S.nearest(r,"mutantTypeSetup",60)[:2])
if ai:
    h=ai[0][0]
    for l in ("get %s GameObject.name"%h,"get %s Transform.localPosition"%h,"get %s Transform.parent"%h,"get %s Transform.parent.position"%h,"call %s Transform.Find char_Hips"%h,"get %s Transform"%h,"find hips 60 max=6","find pelvis 60 max=6"): b(l)
r.cheats(GodMode=True,NoEnemies=True); g.run("wait 1")
