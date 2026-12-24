import sys; sys.argv=["x"]
from fw import *
B_="call static:Fp5 "
def dll5(): fdll(); R_("call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t62/probe5/out/Fp5.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null")
def b5(l): return said(R_(B_+l)[0])
if __name__=="__main__":
    dll5(); print(b5("Blood")); print(b5("Skin")); [print(x.cmd,x.lines[:6],x.error) for x in G.run("find amount max=3","call static:Fp5 Clock",errors_ok=True)]
