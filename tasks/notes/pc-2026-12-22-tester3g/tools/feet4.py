"""feet4.py: FREE camera low and from the side at three seconds of the comparison replay"""
import wp
M="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; L=[]
# the runner at t is on the line; camera 4 m to the east, 1 m up, looking west
for n,(t,x,y,z) in enumerate(((0.779,648.88,92.82,-685.1),(2.386,648.77,92.82,-675.07),(3.976,649.56,92.82,-665.04))):
    L+=["R.At %s Free 100"%t,"call %s._replayCam.Place %s,%s,%s 18 -90"%(M,x+4,y+1.6,z),"wait 0.6","shot fs%d"%n,"wait 0.1"]
wp.go("\n".join(L+["R.Stop"]),40)
