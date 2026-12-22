from z import *
k=1920/1024.; p=os.path.getsize(q.LOG); n=0
for l,x,y in(("deter",103,274),("rival",103,253),("compare",551,455),("watch",617,455)):
    click(x*k,y*k); time.sleep(.6); S("o3-"+l,w=760,wait=.05); print(l,"open",OPEN())
print("LOG:",q.log_since(p)[-1200:])
import subprocess; subprocess.run([sys.executable,"sh.py","o3_all","2","760","o3-deter","o3-rival","o3-compare","o3-watch"])
