from ob import *
"""x_cost.py <kinds,comma> <rounds>: what reading each building costs, the dearest frame of each one"""
M="OverlayPlugin._host._modules[practicerun]"; X,Z=650,-693; ID="t507-ghost"; m=t.log.mark(); B="static:ForestOverlay.Game.BuildWatch"
if not e2e.in_game(G): e2e.load_slot(t,5)
R("set static:Cheats GodMode true","set static:Cheats NoEnemies true","tab close","select "+ID,"go "+ID,"wait 1.5","tp %d 160 %d 0"%(X,Z),"wait .5"); print("t",G.get(P,M+"._timer.Run.Recorder.Elapsed"))
w=lambda:re.search(r"= (\S+)",R("get %s _worst"%B)[0].lines[0]).group(1)
import io,contextlib
for r in range(int(ARG[1])):
    for k in ARG[0].split(","):
        x,z,h,b,rad=dict(WallEx=(X+8,Z+4,8,9,9),Floor=(X,Z+26,11,18,9),Stairs=(X-12,Z+16,4,8,9),LeafShelter=(X-14,Z,4,7,4))[k]; z+=r*3
        e=R("set %s _worst 0"%B)[0].error; f=io.StringIO()
        with contextlib.redirect_stdout(f): put(k,x,z,h,b,None)
        a=w(); R("set %s _worst 0"%B)
        with contextlib.redirect_stdout(f): show(R(probe("Build",x,z-(8.4 if k=="Floor" else 0),rad),"wait 1"))
        print(r,k,"placed",a,"built",w(),e or "",re.findall("built.*",f.getvalue())[-1:][0][:70] if "built" in f.getvalue() else f.getvalue()[-330:],flush=True)
