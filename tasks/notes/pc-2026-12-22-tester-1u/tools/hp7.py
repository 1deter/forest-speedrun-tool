from lt import *
from gm import god
ST=["Health","Stamina","Energy","Fullness","Thirst"]
def stats(): return dict(zip(ST,re.findall(r" = (-?[\d.]+)",R(["get %s Stats.%s"%(LP,k) for k in ST]))))
def setst(): R(["set %s Stats.%s %s"%(LP,k,v) for k,v in zip(ST,(40,55,60,.5,.4))]+["set %s Stats.HealthTarget 40"%LP])
GO="get static:Cheats GodMode"
if __name__=="__main__":
    print("god",god(False)); R(["select zzcab","restart zzcab","wait 2.5"]); setst(); print("waiting",stats()["Health"],R([GO])[-120:-30]); key("11",.1); time.sleep(.3); setst(); time.sleep(1); print("after the first move",stats()["Health"],G("static:Cheats GodMode"))
