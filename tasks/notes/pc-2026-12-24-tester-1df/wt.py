from h import *
import glob
M_="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; C=M_+"._clock"
F=sorted(glob.glob(r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\runs\newgame-e2e-new-game\*.run*"),key=os.path.getmtime)[-1].replace("\\","/")
if 0 and G(M_+"._camOn")!="True":
    import shutil; shutil.copy(F,r"%APPDATA%\..\Local\Temp\claude\s\597069558250\scratchpad\r\t\w.run.fpk")
    r=R(["tab close","call static:System.Reflection.Assembly LoadFrom C:/Users/user/AppData/Local/Temp/claude/s/597069558250/scratchpad/r/t/Hw5.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call static:Hw5 Watch C:/Users/user/AppData/Local/Temp/claude/s/597069558250/scratchpad/r/t/w.run.fpk"]); print(r[-300:])
    for _ in range(25):
        if G(M_+"._camOn")=="True": break
        time.sleep(.3)
    else: sys.exit("not on")
ns=[]
for i,a in enumerate(sys.argv[1:]):
    R(["set %s._camSnap true"%M_,"set %s.T %s"%(C,a),"set %s.Paused true"%C,"set %s._tuck._until 1e9"%M_,"wait .7"]); S("wt%d"%i,w=1280,wait=.1); ns.append("wt%d"%i)
from k import sheet
sheet("WT",ns,c=2,w=900)
