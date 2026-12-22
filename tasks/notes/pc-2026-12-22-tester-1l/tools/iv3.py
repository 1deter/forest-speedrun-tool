from z import *
import subprocess
RES(1920,1080); print(G("%s Inventory.CurrentView"%LP)); sys.argv[1:] or sys.argv.append("both")
for pre,k in (("inv","0F"),("book","21")):
    if sys.argv[1] not in ("both",pre): continue
    ns=[]
    def sh(l): n="%s-%s"%(pre,l); S(n,w=960,wait=.05); ns.append(n)
    def info(l): print("%-16s view %s open %s lock %s visible %s held %s"%(l,G("%s Inventory.CurrentView"%LP),OPEN(),G("static:UnityEngine.Cursor lockState"),G("static:UnityEngine.Cursor visible"),re.findall(r"\] (\d+)",R([q.HELD]))))
    key(k); time.sleep(1.8); info(pre); sh("before"); key(F2); time.sleep(.8); info("F2")
    click(188*2,57*2); time.sleep(.5); sh("settings"); front(); I.point_at(1000,700)
    for _ in range(5): I.mouse(0,0,-120,0x800); time.sleep(.05)
    time.sleep(.5); sh("wheel"); info("wheel")
    click(77*2,57*2); time.sleep(.5); sh("runs")
    key(ESC) ; time.sleep(.5); OPEN()=="True" and (key(F2),time.sleep(.5)); info("closed"); sh("closed")
    for dx,dy in((12,0),(0,12)):
        for _ in range(12): I.mouse(dx,dy,0,1); time.sleep(.02)
    time.sleep(.4); info("moved"); sh("moved"); key(k); time.sleep(1.5); info("view closed")
    subprocess.run([sys.executable,"sh.py",pre+"_all","3","640"]+ns)
