"""book2.py: a picture while it opens, then the bag opened out of the open book"""
import wp
O="C:/ForestCopies/x3/out/"
L=["call static:RD546Book Begin","press SurvivalBook 4","wait 0.5","shot c0","wait 0.5","shot c1","press Inventory 4","wait 0.1","shot c2","wait 1","press Inventory 4","wait 1","shot c3","call static:RD546Book End "+O+"book_g.txt"]
wp.go("\n".join(L),50,True)
