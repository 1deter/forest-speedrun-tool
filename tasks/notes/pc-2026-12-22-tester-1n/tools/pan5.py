from pan1 import *
import math
def swing(): front(); I.mouse(0,0,0,2); time.sleep(.08); I.mouse(0,0,0,4); time.sleep(1.5)
def row(): t=R(["type BreakWoodSimple 6"]); return re.findall(r"^#\S+  \S+  (\(.*?\))",t,re.M)
D=os.path.dirname(q.DIR); f=D+r"\segments\zz-row.txt"; b0=open(f).read(); a=None
R(["call BepInEx_Manager OverlayPlugin._host._modules[debugview].ToggleFullbright"])
tgt=(39.47,82.01,668.9)
for x,z,pit in((40.6,669.1,30),(38.3,668.7,30),(40.4,669.1,5),(38.5,668.7,5)):
    yaw=math.degrees(math.atan2(tgt[0]-x,tgt[2]-z))%360
    open(f,"w").write(re.sub(r"spawn .*","spawn    = %.2f 82.20 %.2f %.1f %.1f"%(x,z,yaw,pit),b0))
    R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","select zzrow","restart zzrow","wait 2.5"]); a=row(); S("pan5a",w=800); c=G("camera Transform.position")
    for _ in range(2): swing()
    b=row(); print((x,z,pit),P(),"camera",c,"before",len(a),"after",len(b),set(a)-set(b))
    if len(b)<len(a): break
p=os.path.getsize(q.LOG); S("pan5b",w=800); R(["restart zzrow","wait 2.5"]); c=row(); print("quick load",len(c),"same set",sorted(c)==sorted(a)); S("pan5c",w=800)
R(["call BepInEx_Manager OverlayPlugin._host._modules[debugview].ToggleFullbright"])
