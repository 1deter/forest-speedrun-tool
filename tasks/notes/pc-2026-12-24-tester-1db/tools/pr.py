import sys,subprocess
from pk import *
RM=["call static:TheForest.Utils.LocalPlayer Inventory.RemoveItem 208 9 true false","set static:Cheats GodMode true","set static:Cheats NoEnemies true"]
def th(n):
    z("call static:Zv1 Things %s/../z10/pr_%s.txt"%(O,n),show=False); return [l.split("|")[1][:24]+l.rstrip()[-12:] for l in open(O+"/../z10/pr_%s.txt"%n) if "Timmy" in l or "Axe_Pl" in l or "Manif" in l or "Flint" in l and "Cache1" in l]
A=lambda i:re.findall(r"returned (\S+)",R(["call static:TheForest.Utils.LocalPlayer Inventory.AmountOf %s false"%i]))
if __name__=="__main__":
    print(subprocess.run([sys.executable,"ld0.py"],capture_output=True,text=True).stdout.strip().split("\n")[-1]); o=R(RM); print(re.findall("error.*",o),"has",A(208))
    if sys.argv[1]=="see":
        v=sys.argv[2]; z("call static:Zt1 Arm "+v,"call static:Zu1 Arm "+v); R(["go zzp","wait 3","select zzp"]); print("before",th("0")); m=mark(); watch(); play()
        for s in (5,9,14):
            while float(G(M+"._clock.T"))<s: time.sleep(.2)
            print("T",s,G("camera Transform.position"),th("t%d"%s)); R(["shot pr%d"%s])
        esc(); time.sleep(.3); print("ESC",th("e0")); time.sleep(5); print("ESC+5",th("e5"),A(208)); R(["tp -823 112 879 315","wait 5","shot prE"]); print("walked there",th("w")); since(m,"xception|put back")
