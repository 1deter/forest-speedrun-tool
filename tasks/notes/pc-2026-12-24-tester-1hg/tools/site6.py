"""site6.py: run zz-e as a file to the LOCAL site; prints its id"""
import sys,os,re,json,glob
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\charming-lewin-b089a5"; sys.path.insert(0,W+r"\scripts")
import importlib; m=importlib.import_module("site-smoke"); b="http://127.0.0.1:5085"; B=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay"
s=open(m.FIXTURE,encoding="utf-8").read(); head=s[:s.index("[segment]")]
seg=open(B+r"\segments\zz-e.txt").read().replace("zz-e","s-0000000000e1"); r=open(glob.glob(r"C:\Users\user\AppData\Local\Temp\claude\s\994881144157\scratchpad\zze\*.run")[0],encoding="utf-8").read().replace("anchor|zz-e","anchor|s-0000000000e1").replace("r-f4d6f67f067a4ce7","r-00000000000000e1")
st,t=m.http(b,"POST","/api/register",{"runner":"r-00000000000000e1","name":"tester"}); print(st); tok=json.loads(t)["token"]
print(m.http(b,"POST","/api/runs",head+seg+"\n[attempt]\n"+r,tok,"text/plain"))
