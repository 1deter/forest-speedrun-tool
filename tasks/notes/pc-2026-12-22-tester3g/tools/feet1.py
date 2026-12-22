"""feet1.py: two wavy runs over the spot with three checkpoints (t19 long), then the line and dot heights live"""
import recx
S="s-19a000000001"
def walk(a): return ["axis Vertical 1 12"]+sum([["axis Horizontal %s 0.9"%(a if i%2 else -a),"wait 1"] for i in range(10)],[])+["wait 1.5","release all","wait 0.5"]
I=["call static:RD517Li Lines","shot fe_live%d"]
recx.show(recx.rec("feet_a",["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","wait 0.5"]+walk(0.5)+[I[0],I[1]%1,"status"],S,["select "+S]),("Lines","status"))
recx.show(recx.rec("feet_b",[I[0],"shot fe_live0"]+walk(0.25)+[I[0],I[1]%2],S),("Lines",))
