import sendinput as SI2
g.run('call %s.ShowAt NotDone "RUN PAGE NOT OPENED" "sending runs is off" settings Settings 2 row.general.runs'%u_,"wait 0.5",errors_ok=True); show("front",SI2.bring_to_front())
for sc in (0x56,0x2b):
    SI2.key(0x2a,False); time.sleep(0.15); SI2.key(sc,False); time.sleep(0.08); SI2.key(sc,True); time.sleep(0.08); SI2.key(0x2a,True); g.run("wait 0.4"); pic("f4-%x"%sc); t=texts("f4t"); show(hex(sc),t[:14])
    if "RUNNER" in t: break
g.run("wait 3"); pic("f4-later")
