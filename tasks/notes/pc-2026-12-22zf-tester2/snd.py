"""snd.py: the T-1190 sound probe, step 1: each part's start() count and paths, by a Report after each"""
import b,re
Q="call static:ForestOverlay.Game.SoundProbe "; I="call static:TheForest.Utils.LocalPlayer Inventory."
P=[("still 4 s",["wait 4"]),
("walk 8 s",["axis Vertical 1 8","wait 8.2"]),
("run 6 s",["hold Run 6","axis Vertical 1 6","wait 6.2","release all"]),
("jump x2",["press Jump 4","wait 1.6","press Jump 4","wait 1.6"]),
("axe out",["tp 650 95.3 -693 0","wait 1",I+"AddItem 80 1 true false null",I+"Equip 80 false","wait 2.5"]),
("5 swings at nothing",["press Fire1 4","wait 1.5"]*5+["shot a1"]),
("3 swings at a tree",["tp 620.81 95 -710.6 180","wait 1"]+["press Fire1 4","wait 1.6"]*3+["shot a2"]),
("inventory",["press Inventory 4","wait 1.5","shot a3","press Inventory 4","wait 1.5"]),
("book",["press SurvivalBook 4","wait 2.5","shot a4","axis Horizontal 1 0.2","wait 1","press SurvivalBook 4","wait 1.5"]),
("timed bomb",["tp 650 95.3 -693 0","wait 1",I+"AddItem 29 3 true false null",I+"Equip 29 false","wait 2.5","shot a5","press Fire1 6","wait 1.2","shot a6","wait 7","shot a7"])]
import os
if os.path.exists("../out/snd.txt"): os.remove("../out/snd.txt")
old={}
def rep(txt):
    global old; n={}
    for m in re.finditer(r"(\d+) x (\S+) one-shot (\w+)",txt): n[m[2]]=(int(m[1]),m[3])
    d={k:(v[0]-old.get(k,(0,))[0],v[1]) for k,v in n.items() if v[0]!=old.get(k,(0,))[0]}; old=n; return d
L=[Q+"Begin"]
for n,c in P: L+=["echo == "+n]+c+["call static:RD401 Append ForestOverlay.Game.SoundProbe Report C:/ForestCopies/t29/out/snd.txt"]
cur=""; last=""
for c,r in b.run("\n".join(L),110):
    t="\n".join(r)
    if c.startswith("echo =="): cur=c[8:]
    elif "XX" in c:
        last=t; print("==",cur); print("  ",re.findall(r"(?:Event|private\)): (\d+ call|not found)",t))
        for k,v in rep(t).items(): print("   +%d %s (one-shot %s)"%(v[0],k,v[1]))
    elif "Begin" in c or "rror" in t: print(c[-60:],t[:200])
T=open("../out/snd.txt",encoding="utf-8").read().split("@@\n")[1:]
for (n,_),t in zip(P,T):
    print("==",n,re.findall(r": (\d+ call|not found)",t))
    for k,v in rep(t).items(): print("   +%d %s (one-shot %s)"%(v[0],k,v[1]))
print(T[-1])
