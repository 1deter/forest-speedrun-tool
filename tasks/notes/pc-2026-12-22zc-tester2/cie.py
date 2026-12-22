"""cie.py <n> esc|quick: WATCH pcie.run (a cave entered at 2.0 s, a CIE_Props panel broken at 6.115 s); ended by Esc or a quick load at 7.5 s; then into the caves to look at the 36 panels"""
import b,sys,re,os
n,how=sys.argv[1:3]; P="call static:RD"+n; O="C:/ForestCopies/t26/out-c/cie_"; LOG=r"C:\ForestCopies\2\BepInEx\LogOutput.log"; pos=os.path.getsize(LOG); G="call player GameObject.SendMessage "
U=lambda k:P+"Pan Unlisted %s%s_%s.txt"%(O,how,k)
L=["restart s-16a000000001","waitidle 30","wait 2",U("0start"),P+"Rep Watch C:/ForestCopies/t26/runs/pcie.run s-16a000000001","waitidle 30","wait 5",P+"Rep State",U("1before"),"wait 2",P+"Rep State",U("2broken"),"shot cie_"+how+"0",P+"Rep Stop" if how=="esc" else "restore qlb26","waitidle 30","wait 2","player",U("3surface"),G+"InACave","wait 4",U("4cave"),G+"NotInACave","wait 1","player","shot cie_"+how+"1"]
for c,r in b.run("\n".join(L),75):
    if "State" in c or "player"==c or "Watch" in c or "rror" in " ".join(r): print(c[-34:],"|"," ".join(r)[:200])
import glob
for f in sorted(glob.glob(O+how+"_*.txt")):
    t=[l for l in open(f)]; print(os.path.basename(f),len(t),"panels, whole",sum("renderers 3 cut1 True" in l for l in t),"| the broken one:",[l[l.index("health"):60+l.index("health")] for l in t if "-1298.02, -181.98" in l])
for l in open(LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"cave switch|Replay breaks|camera: (on|off|start)|camera: .*put|xception|PanelKeeper|panels",l): print("  LOG",l[31:210])
