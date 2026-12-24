"""pf5.py: spot zz-e, splits = hit-by-enemy twice; hits by a regular, a skinny one, then an armsy; the end"""
from p507 import *
import p507
p507.ID=ID="zz-e"
def beg():
    dll(); god(False); spot(ID,"checkpoint = event hit-by-enemy\ncheckpoint = event hit-by-enemy\ncheckpoint = event hit-by-enemy\n"); R(["set BepInEx_Manager OverlayPlugin._host._modules[runupload]._enabled.Value true"]); start(); hits(); print("status",G(M+"._timer.Status"))
def ar():
    armsy(); print("status",G(M+"._timer.Status")); print("\n".join(lines(mk(),"split|xception")))
def ending():
    clear(); fin()
if __name__=="__main__":
    for a in sys.argv[1:]: globals()[a]()
