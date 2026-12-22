import subprocess as S,time,re,os,sys
import quick as q
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\tester1-108"
LP="static:TheForest.Utils.LocalPlayer"; M="BepInEx_Manager OverlayPlugin._host._modules[debugview]"; POS="get player Transform.position"
def si(*a): return S.Popen([sys.executable,W+r"\scripts\sendinput.py"]+[str(x) for x in a],cwd=W,stdout=S.PIPE,stderr=S.STDOUT,text=True)
R=lambda c,t=60:q.bridge(c,t)
YAW="get %s._noclip._yaw"%M; PIT="get %s._noclip._pitch"%M; ON="get %s._noclip.On"%M
def V(t,k): return re.findall(re.escape(k)+r" = (\([^)]*\)|\S+)",t)
def log(p,pat): return [l.split("] ",1)[-1][:230] for l in q.log_since(p).splitlines() if re.search(pat,l) and "Bridge #" not in l]
