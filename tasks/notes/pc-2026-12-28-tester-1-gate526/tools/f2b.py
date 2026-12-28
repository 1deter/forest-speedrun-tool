src=open("C:/ForestCopies/t96/f2.py").read()
src=src[:src.index("acts=[")].replace('T_="static:ForestOverlay.Game.GameProfiler Table"','T_="static:ForestOverlay.Game.GameProfiler"').replace('g.get(T_,"_count")','g.get(T_,"Table._count")').replace("get %s._names","get %s Table._names").replace("get %s.%s[%d]","get %s Table.%s[%d]").replace("if X.on(r): X.leave(r)","")
exec(src)
out={}; prof(r,out); f=X.first(r); run("wait 0.5","tp %.2f %.2f %.2f 270"%(f.END,f.Y,f.Z),"wait 2","set static:Cheats NoEnemies true"); time.sleep(3)
import ctypes; q=ctypes.c_longlong(); ctypes.windll.kernel32.QueryPerformanceFrequency(ctypes.byref(q))
for a,z in zip(*out["prof"]): print("SampleActors ticks/calls/max",a,z,"-> mean ms",1000*(z[0]-a[0])/q.value/max(1,z[1]-a[1]),"max ms",1000*z[2]/q.value)
print("following",out["follow"]); fs=sorted((RUNS/N).glob("*.fpk")); print([(p.name,p.stat().st_size) for p in fs])
import shutil; [shutil.copy(p,FO/(N+".run.fpk")) for p in fs[-1:]]
