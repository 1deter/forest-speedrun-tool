"""door2.py: T-2330 1 (5.5 s inside the walk) and 4: a checkpoint on 'enter Cave 5' with checkpoint states"""
from door506 import *
RUN="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; RTM="BepInEx_Manager OverlayPlugin._host._modules[runtimer]"; TM="get static:UnityEngine.Time time"
R(["select zz506door"]); todoor(); a=files(); p=os.path.getsize(q.LOG)
t=R([TM,"press Take","wait .55","capture zz506e",TM,"wait 2.3","capture zz506f",TM,"wait 1.95","capture zz506g",TM,"wait .3","capture zz506h",TM],60); T=[float(x) for x in re.findall(r"time = ([\d.]+)",t)]; print("asked at",[round(x-T[0],2) for x in T[1:]],re.findall(r"error[^\n]*",t)); print("let go",letgo(p),"files",diff(a,files())); print(re.findall(r"in the walk",t))
open(D+"/segments/zz506e.txt","w").write("[segment]\nid       = zz506cp\nname     = zzcp\ncategory = e2e\nspawn    = %s %s %s 104.00 0.00\nstart    = zone %s %s %s 1.50\ncheckpoint = event cave-enter-cave05\nsplit    = Cave\nend      = zone %s 160 %s 3.00\nsplit    = Finish\n"%(DX,DY,DZ,DX,DY,DZ,DX,DZ))
R(["call %s.Reload"%PM,"set %s._cpCapture.Value true"%RUN,"tab close","tp %s %s %s 104"%(DX,DY,DZ),"wait 3","select zz506cp","restart zz506cp","wait 1"],60); a=files(); p=os.path.getsize(q.LOG)
R(["axis Vertical 1 2.5","wait 2.8","press Take",TM,"wait .3"]); print("state",G(RTM+".Run.Recorder.State"),G(RTM+".Run.Recorder.Elapsed")); el0=G(RTM+".Run.Recorder.Elapsed")
print("let go",letgo(p)); el=G(RTM+".Run.Recorder.Elapsed"); print("clock at let-go",el,"files right then",diff(a,files())); R(["wait 1","waitidle 30","wait 1"],60); print("files",diff(a,files())); R(["wait 1"])
print("\n".join(log(p,"heckpoint|let go|xception|captured")[-8:])); S("e0",w=700)
R(["tp %s %s %s 104"%(DX,DY,DZ),"wait 1.5"]); print("surface",P(),caves()); p=os.path.getsize(q.LOG)
R(["call %s.RestartFromCheckpoint 0"%RUN,"waitidle 60"],90); print("clock right after restore",G(RTM+".Run.Recorder.Elapsed"),P(),caves()); R(["wait 1.5"]); print("later",P(),caves()); S("e1",w=700); print("\n".join(log(p,"heckpoint|resumed|xception")[-6:]))
R(["call %s.AbortRun"%RTM,"set %s._cpCapture.Value false"%RUN,"tp %s %s %s 104"%(DX,DY,DZ),"wait 1"])
