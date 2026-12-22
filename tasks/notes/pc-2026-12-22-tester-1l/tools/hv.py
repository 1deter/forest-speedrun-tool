from wt import *
import subprocess
ns=[]
if OPEN()!="True": key(F2); time.sleep(.6)
def hover(x,y,n): front(); I.point_at(x*2-6,y*2); time.sleep(.1); I.point_at(x*2,y*2); time.sleep(.9); S(n,w=960,wait=.05); im=Image.open(os.path.join(SH,n+".jpg")).crop((0,100,560,420)); im.save(os.path.join(SH,n+".jpg")); ns.append(n)
for l,y in(("Freecam",150),("Noclip",172),("Colliders",243),("SkipBigger",352),("Fullbright",375)): hover(80,y,"h-"+l)
key(ESC); time.sleep(.4); dn("17"); time.sleep(.2); up("17"); time.sleep(1.5); S("h-inv",w=960); print("view",G("%s Inventory.CurrentView"%LP),"cursor locked",G("static:UnityEngine.Cursor lockState"),G("static:UnityEngine.Cursor visible")); ns.append("h-inv")
subprocess.run([sys.executable,"sh.py","h_all","3","560"]+ns)
