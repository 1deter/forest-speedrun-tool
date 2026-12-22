from pt import *
import mk,shutil
D=os.path.dirname(q.DIR); PN="get static:ForestOverlay.Game.PanelKeeper KeptList.Count"
def panels(): t=R(["type BreakWoodSimple 25"]); return int(re.search(r"(\d+) object",t).group(1)), re.findall(r"^#\S+  (\S+(?: \(\d+\))?)",t,re.M)
def lg(p): print("\n".join("   "+x[:230] for x in log(p,"PanelKeeper|Replay (break|actor|camera: (on|off))|xception|panel|Quick load|Restart")))
if __name__=="__main__":
    p=os.path.getsize(q.LOG)
    R(["set static:Cheats GodMode true","tp -1297.13 -180.76 1225.08 122","wait 1","call static:TheForest.Utils.LocalPlayer Inventory.Equip 80 false","wait 2"]); i=mk.mk("zzpan",[],None); shutil.copy(D+r"\savestates\segments\%s.fosave"%i,D+r"\savestates\segments\zzpan.fosave")
    open(D+r"\segments\zz-pan.txt","w").write("[segment]\nid       = zzpan\nname     = zz panels\ncategory = zz\nspawn    = -1297.13 -180.76 1225.08 122.00 0.00\nstart    = event first-input\nend      = zone 428.00 78.48 -4.00 4.00\nsplit    = Finish\n")
    R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","select zzpan","restart zzpan","wait 2.5"]); print("at",P(),"panels",panels()[0]); S("pan1a",w=960)
    a=set(panels()[1])
    for k in range(6):
        front(); I.mouse(0,0,0,2); time.sleep(.08); I.mouse(0,0,0,4); time.sleep(1.1); n,b=panels()
        if n<len(a): break
    print("swings",k+1,"panels",n,"gone",a-set(b)); S("pan1b",w=960); lg(p)
