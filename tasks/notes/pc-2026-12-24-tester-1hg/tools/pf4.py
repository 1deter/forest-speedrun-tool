from pf3 import *
import pf1
p507.ID=pf1.ID=ID="zz-s"
CL="BepInEx_Manager OverlayPlugin._host._modules[commandline]"
def mk2():
    R(["set static:Cheats NoEnemies true","tab close"]); spot(ID); R(["go "+ID,"wait 1"]); m=os.path.getsize(LG); R(["call %s.Execute \"starthere %s\" true"%(CL,ID)]); t=time.time(); x=[]
    while time.time()-t<25 and not G(PR+".CurrentHasStartState").startswith("True"): time.sleep(.5)
    print("%.0f s"%(time.time()-t),G(PR+".CurrentHasStartState"),"\n".join(lines(m,"tart state|avestate|starthere")[:6])); S("s_mk",w=900)
    assert G(PR+".CurrentHasStartState").startswith("True")
def run2():
    m=os.path.getsize(LG); R(["go "+ID,"wait 5"]); open("p507.mark","w").write(str(m)); R(["set static:Cheats NoEnemies true","tp 650 95.4 -686 0","wait .8"]); print("status",G(M+"._timer.Status"),P(),G("static:Cheats GodMode")); fall(); S("s_wake",w=900); print("\n".join(lines(m,"Game event|captur|tart state|estor")[:12]))
if __name__=="__main__":
    for a in sys.argv[1:]: globals()[a]()
