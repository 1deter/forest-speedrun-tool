from z import *
import d4
m=mark(); R("restart zzm","waitidle 30","wait 1",timeout=60); go(246,-693,10); time.sleep(27); go(230,-693,10); time.sleep(2.5); since(m,"finished|aborted|xception")
R("call %s %s._timer.SelectComparison Last"%(P,M)); print(g(M+"._timer.ReferenceAttempt.Samples.Count"))
t_,o,_=bag(False); z("call static:Mt2 Older 123 9 %.2f"%(o[("123","Fresh")][0][0]-20))
_s=d4.R
def R2(*l,**k): return _s(*[x for x in l if "SelectComparison" not in x],**k)
d4.R=R2; d4.bagcmp=lambda a,b:None
R(*d4.RD("ba"),"call %s %s.ToggleReplayCamera"%(P,M),"wait 2"); print("on",on(),"length",g(C+".Duration")); play(); time.sleep(26); R("call %s %s.ToggleReplayCamera"%(P,M),"wait 1",*d4.RD("bb")); print("WATCH",d4.rdb("ba")); print("ESC+1",d4.rdb("bb")); time.sleep(16); bag(tag="ESC+17"); time.sleep(3.5); bag(tag="ESC+21")
