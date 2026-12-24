"""house.py: the house marker in the world, in the replay with the bag up, with the bag closed, after ESC"""
import b,json,re
n=open("../out/n.txt").read().strip(); P="call static:RD"+n; j=json.load(open("../out/c2.json")); T=j["T"]; f=j["f"].replace("\\","/"); S="s-28a000000008"
L=["type HomeIcon","restart "+S,"waitidle 20","wait 1.5","shot h0",P+"Rep Watch %s %s"%(f,S),"wait 1.2",P+"Rep At 1.0 FirstPerson 100","wait .5","shot h1","type GUILayer",P+"Rep At %.3f FirstPerson 100"%T["c2_2"][0],"wait .5","shot h2","wait .2","type GUILayer",P+"Rep At %.3f FirstPerson 100"%T["c2_23"][0],"wait .5","shot h3",P+"Rep At %.3f FirstPerson 100"%T["c2_8"][0],"wait .5","shot h4","wait .2",P+"Rep Stop","wait 1.2","shot h5","type GUILayer"]
for c,r in b.run("\n".join(L),60):
    if c.startswith("type") or "rror" in " ".join(r): print(">",c[-50:],"\n  ".join(x[:200] for x in r[:6]))
