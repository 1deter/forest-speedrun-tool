from sm3 import *
for l in("An6","An8","A12","PC1"): lp(l)
lb(); cheat(); R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload"])
for w in("blood","smoke"):
    print(w,Z("call static:Bl1 List %s/bl/%s.txt %s"%(N,w,w))); L=sorted(set(open(N+"/bl/%s.txt"%w).read().splitlines())); print(len(L)); print("\n".join(l[:150] for l in L if "|layer 1|" in l and "prefab" in l)[:2500])
R(["go e2e-hitC","wait 1.5","tab close"]); print(P())
R(["call "+PR+"Stand 650 -697 0","wait .8","call "+PR+"Make Fire","wait .6","call "+PR+"Aim 650 -690 4","wait .2","call "+PR+"Place","wait .3","call "+PR+"Build 650 -690 9","wait 1","call "+PR+"Away"])
r=R(["type Fire2 300"]); print(r[:400])
