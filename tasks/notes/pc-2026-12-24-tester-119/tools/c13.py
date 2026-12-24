import subprocess,sys
from h import *
subprocess.run([sys.executable,"slot.py"],check=False) if 0 else None
p=os.path.getsize(q.LOG); s=open("slot.py").read().replace('"load.py","1"','"load0.py","1"'); exec(s)
R(["capture zz-now","restore zz-now","waitidle 30"],60); print(P()); S("now",w=640); R(["wait 6"])
print("\n".join(l[:260] for l in log(p,"xception|full speed|ickup|failed|scene is invalid|in place: done|stays unloaded")))
print(R(["setting death"])[:1500])
