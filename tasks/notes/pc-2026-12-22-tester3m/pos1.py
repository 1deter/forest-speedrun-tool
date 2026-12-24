"""pos1.py: the item card's height per frame stage, the grey cog's settings in the bag and in the replay of c2"""
import b,json
n=open("../out/n.txt").read().strip(); P="call static:RD"+n; O="C:/ForestCopies/x3/out/"; j=json.load(open("../out/c2.json")); T=j["T"]; f=j["f"].replace("\\","/"); S="s-28a000000008"
L=["restart "+S,"waitidle 20","wait 1","call static:TheForest.Utils.LocalPlayer Inventory.ToggleInventory","wait 1.2",P+"Pos On "+O+"pos.txt",P+"Bag Cur 57 false 0","wait 1",P+"Bag Cur 80 false 0","wait 1",P+"Pos Off",P+"Bag Cur 57 false 0","wait .5","press Combine","wait .6",P+"Pos Cog "+O+"cog.txt run","shot p0","wait .2","call static:TheForest.Utils.LocalPlayer Inventory.ToggleInventory","wait 1.5",P+"Rep Watch %s %s"%(f,S),"wait 1.2",P+"Rep At %.3f FirstPerson 100"%T["c2_6"][0],"wait .4",P+"Pos Cog "+O+"cog.txt replay","shot p1",P+"Rep Stop","wait 1"]
for c,r in b.run("\n".join(L),60):
    if "rror" in " ".join(r): print(c[-60:],r[:3])
