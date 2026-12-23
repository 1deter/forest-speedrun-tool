"""book.py: the book opened and closed twice (once closed fast by the bag), a line per frame"""
import wp
O="C:/ForestCopies/x3/out/"
L=["axis Vertical 1 0.2","wait 0.6","call static:TheForest.Utils.LocalPlayer Inventory.StashEquipedWeapon false","call static:TheForest.Utils.LocalPlayer Inventory.StashLeftHand","wait 1.5","call static:RD546Book Begin","wait 0.3","press SurvivalBook 4","wait 0.25","shot b0","wait 0.2","shot b1","wait 3","call static:RD546Book Info "+O+"book_info.txt","shot b2","press SurvivalBook 4","wait 0.2","shot b3","wait 2","press SurvivalBook 4","wait 2.5","press Inventory 4","wait 0.15","shot b4","wait 1.5","shot b5","press Inventory 4","wait 1.5","call static:RD546Book End "+O+"book_f.txt"]
for c,t in wp.go("\n".join(L),60,True):
    if "Book" in c or "rror" in t: print(c[-40:],"=>",t[:300])
