import sys; W2=sys.argv[1]; sys.argv=["x","none"]
from n10 import *
def heavy():
    w=weather(); R("call %s WeatherSystem.TurnOn Heavy"%w,"set %s WeatherSystem.State Raining"%w,"wait .5"); print("rain",G.get(w,"WeatherSystem.State"),G.get(w,"WeatherSystem.Raining"),G.get(w,"WeatherSystem.CurrentType"),flush=True)
BASE="tp -940 %.1f -704 0"
def col(): return [G.get(o[0],"RainCollector."+f) for o in objs("RainCollector",3000)[:1] for f in ("_source._amount","_lastUpdateTime","enabled")]
if W2=="rec":
    heavy(); R("restart zzr","waitidle 30","wait 1","tab close",timeout=60); m=mark(); go(635,-693,20); R("wait 1",BASE%(gy(-940,-704)+2.4)); time.sleep(4); print("at base",col()); time.sleep(15); R("shot rr"); print("15 s later",col()); R("tp 635 95 -693 270","wait .7"); go(597,-693,20); time.sleep(3.2); since(m,"finished|aborted|xception"); shot("rr")
if W2 in("rep","ctl"):
    slot_back("rainbase"); heavy(); R("go zzr","wait 2","select zzr","tab close"); cmpbest("Last"); a=col()
    R("call static:JSONLevelSerializer SerializeLevelToFile zd_%s_a"%W2); snap(W2+"_a"); m=mark(); print("start",a,flush=True)
    if W2=="rep":
        watch(); seek(6); play()
        while T()<17: time.sleep(.1)
        print("in the replay",G.get("camera","Transform.position"),col()); esc()
    else: time.sleep(13)
    t0=time.time(); time.sleep(10); print("10 s later, raining",G.get(weather(),"WeatherSystem.Raining"),col()); R("call static:JSONLevelSerializer SerializeLevelToFile zd_%s_b"%W2); snap(W2+"_b"); diff(W2+"_a",W2+"_b"); since(m)
