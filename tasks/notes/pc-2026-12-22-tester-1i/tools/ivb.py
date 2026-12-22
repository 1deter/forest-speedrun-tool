from wt import *
import subprocess
pre=sys.argv[1]; ns=[]
def sh(l): n="%s-%s"%(pre,l); S(n,w=960,wait=.05); ns.append(n)
def info(l): print("%-22s view %s open %s lock %s visible %s held %s"%(l,G("%s Inventory.CurrentView"%LP),OPEN(),G("static:UnityEngine.Cursor lockState"),G("static:UnityEngine.Cursor visible"),re.findall(r"\] (\d+)",R([q.HELD]))))
info("start"); key(F2); time.sleep(.8); info("F2"); sh("open")
ck(365,57); time.sleep(.5); sh("settings"); front(); I.point_at(1000,700); 
for _ in range(5): I.mouse(0,0,-120,0x800); time.sleep(.05)
time.sleep(.5); sh("wheel"); ck(395,365); ck(630,365); time.sleep(.3); info("clicked over items"); sh("clicked")
ck(83,57); time.sleep(.4); sh("practice")
key(ESC); time.sleep(1); info("closed by ESC"); sh("closed")
for dx,dy in((-12,0),(0,8)):
    for _ in range(12): I.mouse(dx,dy,0,1); time.sleep(.02)
time.sleep(.5); info("mouse moved"); sh("moved")
subprocess.run([sys.executable,"sh.py",pre+"_all","3","640"]+ns)
