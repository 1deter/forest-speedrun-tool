"""cw.py <x> <y> <prefix> [pre act lines ;-separated]: a click, then shots at about .2 .6 1.2 2.5 4 6 9 s, with walls / caves / time scale; the log's own lines"""
import act,b,sys,os,quick,re
x,y,p=sys.argv[1:4]; pos=os.path.getsize(quick.LOG)
L="\n".join(sys.argv[4].split(";"))+"\n" if len(sys.argv)>4 else ""
act.run(L+"click %s %s"%(x,y))
G=["get static:UnityEngine.Time timeScale","get static:TheForest.Utils.LocalPlayer IsInCaves","get player Transform.position"]
S=[]
for i,w in enumerate((.05,.35,.6,1.2,1.5,2,3)): S+=["wait %s"%w,"shot %s%d"%(p,i)]+G
for c,r in b.run("\n".join(S),60):
    t=" ".join(r); m=re.search(r"= (.*?)  \(",t)
    if c.startswith("get"): print("  ",c.split()[-1][-12:],m[1] if m else t[:100],end="")
    elif c.startswith("shot"): print("\n",c,end="")
print()
for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"\[Error|\[Warn|xception|Replay|WATCH|Watch|cave|walls|Overlay (open|clos)|window",l) and "Bridge" not in l: print("LOG",l[:260])
