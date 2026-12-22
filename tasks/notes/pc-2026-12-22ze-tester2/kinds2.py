"""kinds2.py <HIDDEN|FAINT>: three different runs: PB, last, best segments' tags; ghost post ahead of a slow walk; failed line; finished line seen back; an old recording's replay line"""
import b,sys,re,subprocess
S="s-28a000000008"; M="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; P="call static:RD306"; beh=sys.argv[1]
L=["setting views.lines.behind "+beh,"set static:Cheats GodMode true","set %s._extraCfg.Value last"%M,"set %s._ghostLookCfg.Value Marker"%M,"select "+S,"restart "+S,"waitidle 20",
 "axis Vertical 1 9","axis Horizontal 0.35 5","wait 5.4","release all","wait 0.3","restart "+S,"waitidle 20","wait 1.5",P+"Li Lines","shot k0",
 "axis Vertical 0.45 5","axis Horizontal -0.3 5","wait 1.7","shot k1","wait 0.5","shot k1b","wait 0.3","release all",
 "restart "+S,"waitidle 20","wait 1.2",P+"Li Lines","shot k2","axis Vertical 1 6","axis Horizontal -0.4 1","wait 1","axis Horizontal 0.4 1","wait 3.6","release all","tp 653 95.05 -656 190","wait 1","shot k3","wait 0.4"]
for c,r in b.run("\n".join(L),80):
    t=" ".join(r)
    if "Li " in c or "rror" in t: print(c[-45:],"|",t.split("returned")[-1][:300])
subprocess.run([sys.executable,"img.py","../out/kinds2_%s.jpg"%beh,"960","k0","k1","k1b","k2","k3"])
