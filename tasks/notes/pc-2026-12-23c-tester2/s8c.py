"""s8c.py run|watch: trip wire, water collector, crane, zipline, rock thrower (built before the run)"""
from R import *
import sys
S="s-28a000000008"
def h(ty): return re.search(r"(#-?\d+)\s",val(q(["type %s 90 max=1"%ty])))[1]
if sys.argv[1]=="run":
    q(["tp 650 95.1 -693 0 0","wait .5"]); w=h("RainCollector"); t=h("TripWireTrigger"); G="get %s CraneTrigger._platformTr.localPosition"%h("CraneTrigger")
    r=Script("s8c",S)
    r.do("call %s RainCollector._source.AddWater 5"%w,"wait .3","tp 650.05 95.1 -690.6 0 0","~Q Pitch 35","wait .7"); r.shot("collector full"); r.do("get %s RainCollector._source._amount"%w,"hold Take 1.2","wait 1.5"); r.shot("after a drink"); r.do("get %s RainCollector._source._amount"%w)
    r.do("tp 639.6 96.6 -676 0 0","~Q Pitch 0","wait .8","press Take 4","wait 1"); r.shot("on the crane"); r.do(G,"axis Vertical 1 2.2","wait 1.2"); r.shot("going up"); r.shot("up",1.2); r.do(G,"press Take 4","wait 1")
    r.do("tp 645 95.1 -684 305 0","~Q Pitch -5","wait .5"); r.shot("crane from below")
    r.do("tp 657 95.1 -683.6 0 0","wait .8","press Take 4","wait 1.5"); r.shot("rock thrower"); r.do("press Fire1 4","wait .4"); r.shot("thrower fired"); r.do("press Take 4","wait 1")
    r.do("tp 664 95.1 -708 0 0","~Q Pitch 5","wait .5"); r.shot("trip wire"); r.do("call %s TripWireTrigger.OnTripped"%t); r.shot("tripped",.3); r.shot("1.5 s after",1.2)
    r.do("tp 690.4 102.6 -735.6 317 0","wait .8","press Take 4","wait .5"); r.shot("zipline in"); r.shot("zipline",.5); r.shot("zipline end",2.5)
    r.go()
if sys.argv[1]=="watch": watch("s8c")
