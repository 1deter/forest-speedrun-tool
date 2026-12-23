from s3 import *
import sys
F="C:/Users/user/AppData/Local/Temp/claude/s/007227396162/scratchpad/keep/ce/20261223_170854_42.275.run.fpk"; PC="%s._replayPromptsCfg.Value"%M
O=RUNS+"/s-28a000000008/20261223_170854_42.275.run.fpk"
pos=os.path.getsize(quick.LOG)
q(["set %s false"%PC]); print(ask("~Rep Watch %s s-28a000000008"%F)[:40]); time.sleep(4.5)
q(["~Rep At 26.5 FirstPerson 1","wait .3","shot k0","~Rep At 32.2 FirstPerson 1","wait .3","shot k1","~Rep Stop","set %s true"%PC,"wait 1"],60); log(pos,r"xception|\[Error|\[Warn|cards|prompts"); pos=os.path.getsize(quick.LOG)
import shutil
old=glob.glob("../runs/20261223_115711*")[0]; T="C:/Users/user/AppData/Local/Temp/claude/s/007227396162/scratchpad/keep/old.run.fpk"; shutil.copy(old,T)
print("--- old"); print(ask("~Rep Watch %s none"%T)[:200]); time.sleep(4.5); q(["~Rep At 10 FirstPerson 1","wait .3","shot k2","~Rep At 30 FirstPerson 1","wait .3","shot k3","~Rep Stop","wait 1"],60); log(pos,r"xception|\[Error|\[Warn|cards|prompts|lines")
strip("k",["prompts off 26.5","prompts off 32.2","old run 10","old run 30"],4,"s10",(0,540,960,1080),440)
a=Image.open("../out/s5.jpg"); b_=Image.open("../out/s10.jpg"); o=Image.new("RGB",(1760,a.height+b_.height)); o.paste(a,(0,0)); o.paste(b_,(0,a.height)); o.save("../out/s510.jpg",quality=85)
