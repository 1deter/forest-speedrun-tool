import sys; sys.argv=["x"]
from c1 import *
def dll8(): dll5(); R_("call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t64/probe8/out/Fp8.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null")
Q=lambda l: said(R_("call static:Fp8 "+l)[0])
BD="C:/ForestCopies/t64/b"; os.makedirs(BD,exist_ok=True)
def QT(n,m,a="x"): v=Q("To %s/%s.txt %s %s"%(BD,n,m,a)); return open(BD+"/"+n+".txt",encoding="utf-8").read() if v.startswith("ok") else v
if __name__=="__main__":
    dll8(); L=Tail()
    R_("set static:Cheats NoEnemies true","set static:Cheats GodMode true","tab close","select e2e-hitC3","restart e2e-hitC3","wait 1.5",timeout=60)
    R_("tp 650 95.1 -693 0"); print(Q("Rec %s/live.txt 0.25"%BD)); time.sleep(float(20)); a=QT("all","Birds","all"); print(len(a.split("\n")),[x[:150] for x in a.split("\n") if x[:1].isdigit()]); R_("shot birds"); shots(lib.Path("C:/ForestCopies/t64"),["birds"]); Q("Stop"); logs_(L)
