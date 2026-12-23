from cl import *
from q1a import sh_,ns
import stat,subprocess
LF=os.path.join(C,"locations","my-spots.txt") if isinstance(C,str) else r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\locations\my-spots.txt"
def seg(): 
    d=os.path.join(os.path.dirname(os.path.dirname(LF)),"segments"); return [(f,m) for f in os.listdir(d) for m in re.findall(r"id\s+= (spot\.zz\S*)\s+name\s+= (.*)",open(os.path.join(d,f),encoding="utf-8-sig").read())]
def SN(n): S(n,w=1100); ns.append(n)
p=pos(); u(600,203); ctl("1E"); t("zz edited one"); key(ENT); time.sleep(.6); SN("w1"); time.sleep(.6); print("seg after edit",seg())
os.chmod(LF,stat.S_IREAD); print("read-only",not os.access(LF,os.W_OK))
u(965,127); time.sleep(.3); SN("w2"); u(965,127); time.sleep(.6); SN("w3"); print("seg after delete",seg()); time.sleep(2); print(L(p,"Practice|Segments|xception",20,300)); sh_("w4",2,900)
