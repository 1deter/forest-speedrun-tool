from z import *
import d4
slot_back("meatX"); time.sleep(1); bag(tag="X loaded")
z("call static:Mt2 Older 123 9 200"); R("go zzm","wait 2","select zzm","call %s %s._timer.SelectComparison Last"%(P,M)); h=slot(); R(*d4.RD("s1"),"call %s %s.ToggleReplayCamera"%(P,M),"wait 2"); print("on",on()); play(); time.sleep(5); print("cam",on()); R("call %s %s.ToggleReplayCamera"%(P,M),"wait .6",*d4.RD("s2"),*save_lines(h)); print("WATCH",d4.rdb("s1")); print("before the save",d4.rdb("s2"),flush=True); load(); bag(tag="AFTER A REPLAY, loaded")
