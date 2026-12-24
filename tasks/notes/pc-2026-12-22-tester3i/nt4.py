"""nt4.py: the same paused replay: moon's transform against its parent, and Clock.Dark held true for a second; then live at 153.456 the same reads"""
from nt1 import *
q=["get %s %s"%(A,p) for p in("Instance.Moon.transform.localEulerAngles","Instance.Moon.transform.forward","Instance.Moon.transform.parent.eulerAngles","Instance.Sun.transform.eulerAngles","Instance.Sun.transform.parent","Instance.TimeOfDay","Instance.DelayedTimeOfDay")]+["get static:Clock Dark"]
go(q+["set static:Clock Dark true","wait 0.05"]+q[:2]+["wait 1"]+q[:2]+q[-1:]+["echo TOD_153","set %s Instance.TimeOfDay 153.456"%A,"wait 0.05"]+q[:4]+q[-1:]+[W+"Stop","wait 1","echo LIVE","set %s Instance.GameTimeScale 0"%A,X+"Tod 153.456","wait 2"]+q+["set %s Instance.GameTimeScale 1"%A],40)
