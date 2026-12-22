"""s18b.py: a run with a dive in Lake 2, then cold skin; effects logged as drawn"""
import recx,os
P="call static:RD534Pv "; F="s18b_look.txt"; S="s-71a000000001"; V="call static:TheForest.Utils.LocalPlayer Stats.PlayerVariations.UpdateSkinVariation false false false "
for f in (F,"s18b_live.txt"):
    if os.path.exists("../out/"+f): os.remove("../out/"+f)
N=lambda s:P+"Note "+s
L=["shot l18b0","axis Vertical 1 0.15","wait 0.5",P+"On s18b_live.txt","wait 0.5",N("DIVE"),"tp 680 55 357 90","wait 1.2","shot l18b1","axis Vertical 1 1","wait 1.8","shot l18b2",N("OUT"),"tp 602 62.6 357 90","wait 2","shot l18b3",N("COLDSKIN")]+[V+"true"]*40+["wait 1",P+"Look false %s cold"%F,"shot l18b4","tp 600 62.6 330 90","wait 1",P+"Off"]
r=recx.rec("s18b",L,spot=S,pre=["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","wait 1"],timeout=70)
for c,t in r:
    if ("Pv" in c and "Note" not in c) or "rror" in t: print(c[-40:],"=>",t[:200])
