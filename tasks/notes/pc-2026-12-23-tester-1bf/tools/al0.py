from item1 import *
import shutil,glob
C=os.path.dirname(q.DIR); 
print(R(["tp 428 78.48 -4 50","wait 1",I_+"Equip 80 false","wait 1.5",I_+"Equip 48 false","wait 1.5",q.HELD,I_+"AmountOf 80 false",I_+"AmountOf 48 false"])[-700:])
S("al0",w=900); print(R(["capture zzal","waitidle"])[-200:])
b="""[segment]
id       = %s
name     = %s
category = zz
spawn    = 428.00 78.48 -4.00 50.00 0.00
start    = event first-input
%scheck    = zone 430.60 78.48 -1.80 1.50
split    = Zone
check    = item 80 change
split    = Axe
check    = item 48 change
split    = Lighter
end      = zone 434.60 78.48 1.60 1.80
split    = Finish
"""
for i,n,x in(("zzal","zz axe quick",""),("zzalf","zz axe full","restore  = load\n")):
    t=b%(i,n,""); t=t.rstrip("\n")+"\n"+x; open(os.path.join(C,"segments","zz-%s.txt"%i),"w",newline="\n").write(t)
    shutil.copy(max(glob.glob(os.path.join(C,"savestates","zzal*.fosave")),key=os.path.getmtime),os.path.join(C,"savestates","segments",i+".fosave"))
print(R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","spots zz","set BepInEx_Manager OverlayPlugin._host._modules[practicerun]._cpCapture.Value true"])[-900:])
