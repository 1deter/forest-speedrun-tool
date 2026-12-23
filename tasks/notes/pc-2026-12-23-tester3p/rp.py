"""rp.py: read places and picture after a restart. fin(spot): runs it to its finish; look(name): shot + places"""
import act,b,re,os,quick
def look(n):
    L=["shot "+n]+["get %s Transform.position"%x for x in("player","player_BASE","MainCamNew")]+["get static:UnityEngine.Time timeScale"]
    o=[]
    for c,r in b.run("\n".join(L),30):
        if c.startswith("get"):
            m=re.search(r"= (.*?)  \("," ".join(r)); o.append(m[1] if m else " ".join(r)[:80])
    print(n,"player",o[0],"| base",o[1],"| cam",o[2],"| ts",o[3])
def fin(s,secs=8):
    b.run("\n".join(["set static:Cheats GodMode true","restart "+s,"waitidle 20","wait .6","axis Vertical 1 %s"%secs,"wait %s"%(secs+.8)]),40)
