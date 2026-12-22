from lt import *
R(["restart zzcw","wait 1.5"]); L=lambda: re.findall(r"= \(([^)]*)\)",R([LOOK]))
a=L(); move(16,30,0); time.sleep(.2); print("480 px turn",a,L())
ns=[]
for y in (122,170,215,260,300):
    R(["tp -1300.3 -180.6 1226.3 %d"%y,"wait .8"]); S("cy%d"%y,w=480,wait=.05); ns.append("cy%d"%y)
    b=P(); dn("11"); time.sleep(2.5); up("11"); print(y,L(),b,P())
import subprocess; subprocess.run([sys.executable,"sh.py","cy_all","3","480"]+ns)
