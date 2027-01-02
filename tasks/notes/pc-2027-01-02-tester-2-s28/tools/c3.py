# step 5 again with his eyes on the chair after the RESTART (the state looks west); 8 in the chair with the real E key hammered over the whole load
at=B_()[1]; LOOKC=["tp %.2f %.2f %.2f 180"%(at[0],LAND[1]+.1,at[2]+2.2),*S.tilt(25),"wait 1"]
for how in ("turned","turned 2"):
    come(); T_(); st_("5: seated"); g.run("restart e2e-s28-nr","wait 1",timeout=240); st_("5: RESTART"); g.run(*LOOKC); st_("5: looks at it"); T_(); st_("5: E"); T_(); st_("5: E again")
def hammer(line,sec=2.5,gap=0.025):
    """the real E key, down and up every `gap` s from before the line until after it; how often it was pressed"""
    SI.bring_to_front(); time.sleep(.3); stop=[False]; n=[0]
    def press():
        while not stop[0] and u.GetForegroundWindow()==hw: SI.key(0x12,False); time.sleep(gap); SI.key(0x12,True); time.sleep(gap); n[0]+=1
    th=threading.Thread(target=press); th.start(); q=g.run(line,timeout=240,errors_ok=True); time.sleep(.4); stop[0]=True; th.join(); SI.key(0x12,True); g.run("wait 1"); return n[0],[v.error for v in q if v.error],"front",u.GetForegroundWindow()==hw
for k in range(4):
    come(); T_(); st_("8: seated"); mk=r.mark(); show("E pressed",hammer("restart e2e-s28-chr" if k%2 else "restore e2e-s28-chair")); st_("8: after"); walk(); show(errs(mk)[:3],tells(mk))
