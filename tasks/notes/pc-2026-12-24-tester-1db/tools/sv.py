"""sv.py on|off <n>: a fresh load of slot 1, dump, WATCH zzr, dump at the far end, ESC, 15 s, dump"""
import sys; W_,N_=sys.argv[1:3]
from bk import *
import subprocess,shutil
print(subprocess.run([sys.executable,"ld0.py"],capture_output=True,text=True).stdout.strip().split("\n")[-1]); 
L_=os.path.expanduser(r"~\AppData\LocalLow\SKS\TheForest"); t="%s%s_"%(W_,N_)
z("call static:Zt1 Arm %s"%("true" if W_=="on" else "false"),"call static:Zu1 Arm %s"%("true" if W_=="on" else "false"))
R(["set static:Cheats Creative false","set static:Cheats GodMode true","set static:Cheats NoEnemies true","go zzr","wait 4","select zzr"])
def dump(n):
    o=z("call static:JSONLevelSerializer SerializeLevelToFile zd_"+t+n,"call static:Zv1 Things %s/../z10/th_%s%s.txt"%(O,t,n),show=False); print(n,re.findall(r"(?:returned|error).*",o))
print("start",P()); m=mark(); dump("a"); watch(); play()
while float(G(M+"._clock.T"))<18: time.sleep(.3)
print("far",G("camera Transform.position"),G(M+"._clock.T")); dump("b")
while float(G(M+"._clock.T"))<27: time.sleep(.3)
esc(); time.sleep(15); print("cam",on(),P()); dump("c"); since(m,"xception|far views|not put|a save")
