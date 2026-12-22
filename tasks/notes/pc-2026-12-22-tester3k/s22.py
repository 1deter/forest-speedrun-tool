"""s22.py: runs with a bare and an upgraded axe; a piece added in the middle; frames over 24 ms logged"""
import recx
P="call static:RD534Pv "; I="call static:TheForest.Utils.LocalPlayer Inventory."; G="call static:RD534Gc "
pre=["set static:RD534Gc Thr 24",I+"AddItem 80 1 true false null"]
E=[I+"Equip 80 false","wait 1.5"]
A=["axis Vertical 1 0.15","wait 0.5"]+E+[P+"Bare",P+"Held false","wait 1","shot u22bare","tp 650 96 -664 0","wait 1"]
B=[I+"Equip 80 false","axis Vertical 1 0.15","wait 1.5",P+"Bare",P+"Cache",P+"Stick 37 3 0.1",P+"Stick 42 2 0.4","wait 1",P+"Held false","shot u22a","wait 1.5",G+"On C:/ForestCopies/x3/out/gc22.txt",G+"Note stick",P+"Stick 60 1 0.6",P+"Held false","wait 1","shot u22b","wait 1",G+"Note clothes",P+"Wear 15,24,6,1","wait 1",P+"Do GotMud -","wait 1",P+"Wear 9","wait 1",P+"Wear 21,4","wait 1",G+"Off",P+"Look false s22_x.txt end","tp 650 96 -664 0","wait 1"]
for n,L in (("u0",A),("u1",B)):
    for c,t in recx.rec(n,L,pre=pre,timeout=50):
        if "Pv" in c and "Wear" not in c or "rror" in t: print(c[-24:],"=>",t[t.find("returned")+9:][:420])
