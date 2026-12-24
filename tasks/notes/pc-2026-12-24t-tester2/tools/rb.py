"""run B, item 6"""
import sys; sys.argv=["fa","x"]
import fa; from fa import *; from bur import bdl,B
import math,json
fa.ID="e2e-burnP"; X,Y,Z=729.1,86.8,-663.8; fa.PX,fa.PY,fa.PZ=X,Y,Z
S=[]; OU="C:/ForestCopies/t70/out"
def yaw(x,zz,X=X,Z=Z): return math.degrees(math.atan2(x-X,zz-Z))
def sn(n): v=q("Clock"); R_("shot rb_"+n); S.append([n,float(v.split()[-1])])
def at(t0,s):
    while time.time()-t0<s: time.sleep(.02)
def main():
    e2e.to_title(t); e2e.load_slot(t,5); fdll(); bdl(); cheats(); R_("set static:Cheats NoEnemies true")
    L=Tail(); m=begin(fa.ID,yaw(725.4,-668.2)); print(B("Rec %s/rb_run1.txt 729 -664 16 0.1"%OU))
    print(B("Burn 725.4 -668.2")); t0=time.time()
    for s in (.5,2,4,6,7.5,8.5,11): at(t0,s); sn("a%s"%s)
    R_("tp %.2f %.2f %.2f %.1f"%(X-1,Y,Z,yaw(734.9,-657.1))); print(B("Burn 733.1 -660.1"),B("Burn 734.9 -657.1"),B("Burn 719.9 -666.7")); t0=time.time()
    for s in (1,4): at(t0,s); sn("b%s"%s)
    print(B("Burn 737.6 -665.9")); at(t0,7); print(B("Cut 737.6 -665.9"))
    for s in (7.5,10,14,19): at(t0,s); sn("b%s"%s)
    print(B("Stop"))
    R_("tp 591 62.9 -545 0","wait 2.5"); print(B("Rec %s/rb_run2.txt 591 -538 16 0.1"%OU)); print(B("Burn 591.6 -540.1")); t0=time.time(); at(t0,1); sn("c1"); at(t0,2); z("call static:Zp1 Go 591.6 -540.1 5",show=False)
    for s in (3,5,7,9,12,16): at(t0,s); sn("c%s"%s)
    print(B("Stop")); R_("tp 591 62.9 -545 0"); finish(m); json.dump(S,open(OU+"/rb.json","w")); shots(OUT,["rb_"+k for k,_ in S]); logs2(L)
    import shutil
    for k,_ in S: shutil.move(str(OUT/("rb_%s.png"%k)),OU+"/rb_%s.png"%k)
    sheet(["rb_"+k for k,_ in S],"rb.jpg",480,4)
from z import sheet,z
main()
