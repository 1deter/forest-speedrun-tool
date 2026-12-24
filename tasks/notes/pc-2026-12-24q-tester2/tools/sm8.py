from sm import *
n=A0[0]
R("restart zzs","waitidle 30","wait 1","tab close",timeout=60); time.sleep(5); p0=pos(); snap(n+"_pre"); plants(n+"_pre"); time.sleep(4); R("restart zzs","waitidle 30",timeout=60); go(p0[0]-12,p0[2]+4,4); time.sleep(9)
R("call %s %s._timer.Run.Abort"%(P,M),"tp %s %s %s 284"%p0,"wait 5"); snap(n+"_post"); plants(n+"_post"); diff(n+"_pre",n+"_post"); pdiff(n+"_pre",n+"_post")
