# START GAME, both worlds, both skip, both at control: python go.py <tag>
from lib import *
t=time.time(); a=marks(sys.argv[1]); C.begin(h,print)
C.until("the host's world",60,lambda:C.world(h)); C.until("the second world",90,lambda:C.world(j)); skip()
for x,m in ((h,a[0]),(j,a[1])): print(x.name,logwait(x,m,r"Co-op run: (the host|a teammate)[^\n]*control[^\n]*",50))
for x,m in ((h,a[0]),(j,a[1])): print(x.name,logwait(x,m,r"Run mode: attempt \d+ started[^\n]*",5))
for x in (h,j):
    f=sorted([os.path.join(d,f) for d,_,fs in os.walk(x.root+r"\BepInEx\config\ForestOverlay\run-reports") for f in fs],key=os.path.getmtime)[-1]
    print(x.name,re.findall(r"^team.*",open(f,encoding="utf-8",errors="replace").read(),re.M))
pic(sys.argv[1]+"-control"); print("%.0f s"%(time.time()-t))
