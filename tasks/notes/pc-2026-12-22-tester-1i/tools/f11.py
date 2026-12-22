from f5 import *
b=open("BASE").read(); A="%s Stats.AirBreathing."%LP
UR="set %sUseRebreather false"%A; Q=["get %sUseRebreather"%A,"get %sCurrentLungAirTimer.Elapsed.TotalSeconds"%A,"get %sDamageCounter"%A,HP,ON]
def rd(l): 
    v=re.findall(r"= (\S+)",R(Q)); print(l,P(),v,flush=True); return v
if isOn(): key("4A")
x,y,z=[float(v) for v in sys.argv[1:4]]; T=float(sys.argv[4])
R(["restart "+b,"wait .3","setting game.godmode false","tp %s 60 %s"%(x,z)]); nc(); flyto(x,y,z); R([UR]); t0=time.time(); p=os.path.getsize(q.LOG); k=0
while time.time()-t0<T:
    time.sleep(1.5); v=rd("%.0f s"%(time.time()-t0)); 
    if v[0]=="True": R([UR])
    if v[-1]=="False": S("lost",w=700); print(R(["find '' 25 max=1","find hark 60 max=6","type sharkAttack 80 max=4"])[-500:]); break
    
S("lung2",w=700)
if isOn(): key(ESC); time.sleep(.5); rd("off")
print([l for l in log(p,"oclip|eath|xception") ])
R(["setting game.godmode true","restart "+b])
