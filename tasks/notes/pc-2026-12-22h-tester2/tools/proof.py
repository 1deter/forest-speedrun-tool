"""proof.py <S> <pfx> <pose|-> : shots normal / off / ShadowsOnly of every blocking mesh; mean brightness and differences."""
import sys,re; S,p,pose=sys.argv[1:4]; sys.path.insert(0,S); import b
from PIL import Image,ImageChops,ImageStat
D="BepInEx_Manager OverlayPlugin._host._modules[debugview]."
N=["Cave_Blockers/"+n for n in re.search(r'N="([^"]+)"',open(S+"/blk.py").read())[1].split()]
r=b.run("inspect Sections/EndGame_Blocking\ninspect Caves/Cave_Blockers",20)
E=[]
for l in (r[0][1] if r else []):
    m=re.match(r"\s+#-?\d+ (.+?)  \{.*MeshRenderer",l)
    if m: E.append("Sections/EndGame_Blocking/"+m[1])
print("endgame blocking:",E)
T=[t for t in N+E if ' ' not in t]
s=lambda f,v:["set %s MeshRenderer.%s %s"%(t,f,v) for t in T]
L=["call "+D+"_freeCam.Place "+pose] if pose!="-" else []
L+=["set static:UnityEngine.Time timeScale 0","wait 0.5","shot %s0"%p,"wait 0.2","shot %s0r"%p]+s("enabled","false")+["wait 0.3","shot %s1"%p]+s("enabled","true")+s("shadowCastingMode","ShadowsOnly")+["wait 0.3","shot %s2"%p]+s("shadowCastingMode","TwoSided")+["set static:UnityEngine.Time timeScale 1"]
for c,x in b.run("\n".join(L),60):
    if x and "error" in x[0]: print(c,x[0][:120])
B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"+"\\"
I={k:Image.open(B+p+k+".png").convert("RGB").crop((0,120,1500,820)) for k in("0","0r","1","2")}
m=lambda i:sum(ImageStat.Stat(i).mean)/3
print({k:round(m(i),2) for k,i in I.items()},"diff to normal:",{k:round(m(ImageChops.difference(I["0"],i)),2) for k,i in I.items()})
