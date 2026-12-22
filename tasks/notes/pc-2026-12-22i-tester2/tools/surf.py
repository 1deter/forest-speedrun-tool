"""surf.py x z yaw : teleport to the terrain's surface there, out of the cave state"""
import sys,re,b
x,z,yaw=sys.argv[1:4]
r=b.run("call static:UnityEngine.Terrain activeTerrain.SampleHeight %s,0,%s\nget static:UnityEngine.Terrain activeTerrain.transform.position"%(x,z),20); t=[" ".join(l) for _,l in r]; print(t[:2])
h=float(re.search(r"returned (-?[\d.]+)",t[0])[1])+float(re.search(r"\(-?[\d.]+, (-?[\d.]+)",t[1])[1])+2.6
for c,l in b.run("call player GameObject.SendMessage NotInACave\ntp %s %.2f %s %s\nwait 2.5\nplayer\nget static:TheForest.Utils.LocalPlayer IsInCaves"%(x,h,z,yaw),40): print(c," / ".join(l)[:200])
