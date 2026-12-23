"""nt1.py: dusk2's replay paused at 27.02, then live at the same clock, place and view with the hands empty; lights and exposure of both"""
import b,re
W="call static:RD519Rep "; X="call static:RD519Wp "; N="call static:RD519Nt "; A="static:TheForestAtmosphere"; I="call static:TheForest.Utils.LocalPlayer Inventory."; H="call static:RD519Hp "
def go(L,t=70): b.show(b.run("\n".join(L),t))
if __name__=="__main__": go(["set static:Cheats GodMode true",X+"Rain off",X+"Tod 60","wait 1",W+"Watch C:/ForestCopies/x3/runs/dusk2.run s-51a000000003","wait 3",W+"View FirstPerson",W+"Seek 24","wait 3",X+"Pa true",W+"Seek 27.02","wait 3",N+"Dump replay","wait 0.5","shot nt_r"])
