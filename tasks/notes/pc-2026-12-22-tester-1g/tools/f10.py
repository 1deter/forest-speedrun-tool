from f5 import *
b=open("BASE").read(); A="%s Stats.AirBreathing."%LP
UR="set %sUseRebreather false"%A; Q=["get %sUseRebreather"%A,"get %sCurrentLungAirTimer.Elapsed.TotalSeconds"%A,"get %sTakingDamage"%A,HP]
def rd(l): print(l,P(),re.findall(r"= (\S+)",R(Q)),flush=True)
if isOn(): key("4A")
R(["restart "+b,"wait .3","setting game.godmode false"])
# control without noclip: does the timer run with UseRebreather off?
R(["tp 1400 20 700","wait 1",UR,"wait 3"]); rd("control 3 s, no noclip")
nc(); flyto(1400,20,700); R([UR]); t0=time.time(); 
for w in(2,36): time.sleep(max(0,t0+w-time.time())); rd("noclip %d s"%w)
S("lung",w=700); p=os.path.getsize(q.LOG); key(ESC); time.sleep(.6); rd("off"); time.sleep(2); rd("off +2 s"); print(log(p,"oclip"))
R(["setting game.godmode true","restart "+b])
