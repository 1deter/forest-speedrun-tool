"""cb.py <pfx> <pose|->: PR 114's switch: normal / normal again / hidden / shown, every blocking mesh's shadow mode each time."""
import sys,re,b
from PIL import Image,ImageChops,ImageStat
p,pose=sys.argv[1:3]
D="BepInEx_Manager OverlayPlugin._host._modules[%s]."
N="Cave1_Blocking Cave2_Blocking Cave3_Blocking Cave4_Blocking Cave5_Blocking Cave6_Blocking Cave7_Blocking Cave_HC_Blocking CaveSnow_Blocking CaveWest_Blocker CaveJunk_Blocking CaveEast_Blocker".split()
T=["Cave_Blockers/"+n for n in N]+["Sections/EndGame_Blocking/"+n for n in ("EndGameCaveEntranceCosy_01","EndGameCaveArtifactCosy_01","EndGameCaveBabyRoomCosy_01","EndGameCaveOfficeCosy_01","EndGameCaveBossCosy_01","EndGameCaveCrawlspaceCosy")]
modes=["get %s MeshRenderer.shadowCastingMode"%t for t in T]
sw="call "+D%"caveblockers"+"SetHidden "
L=(["call "+D%"debugview"+"_freeCam.Place "+pose] if pose!="-" else [])+["set static:UnityEngine.Time timeScale 0","wait 0.6","shot %sA"%p,"wait 0.3","shot %sN"%p,"echo M0"]+modes
L+=[sw+"true","wait 0.5","shot %sB"%p,"echo M1"]+modes+[sw+"false","wait 0.5","shot %sC"%p,"echo M2"]+modes+["set static:UnityEngine.Time timeScale 1"]
G={"M0":[],"M1":[],"M2":[]};n=0
for c,r in b.run("\n".join(L),60):
    r=[x for x in r if not x.startswith("ok (")]
    if "shadowCastingMode" in c: G["M%d"%(n//18)].append(re.sub(r".*= |\s+\(.*","",(r or ["?"])[0])); n+=1
    elif "SetHidden" in c or (r and "error" in r[0]): print(c[-40:],r[:1])
for i,t in enumerate(T): print(t.split("/")[-1],G["M0"][i],G["M1"][i],G["M2"][i])
print("put back equal:",G["M0"]==G["M2"])
B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"+"\\"
I={k:Image.open(B+p+k+".png").convert("RGB").crop((0,120,1500,820)) for k in "ANBC"}
m=lambda i:sum(ImageStat.Stat(i).mean)/3
print({k:(round(m(i),2),"diff",round(m(ImageChops.difference(I["A"],i)),2)) for k,i in I.items()})
