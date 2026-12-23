"""bz.py: the replay that is up: 0.000 paused, bar away while playing and back with SPACE, FREE CAM and PLAYER, end"""
from rbar import *
from hv2 import pt
from sheet2 import grid
p=os.path.getsize(q.LOG)
R(["set %s._clock.Paused true"%M,"set %s._clock.T 12"%M,"wait .5"]); pt(960,600); print("12 s",state(),more())
R(["set %s._clock.T 0"%M,"wait .8"]); print("0 paused",state()); S("bz0",None,1300); time.sleep(1.5); print("0 paused, 1.5 s later",state())
key("39"); print("SPACE at 0:",state()); watch(6); print("then",state()); S("bz1",None,1300)
key("39"); time.sleep(.3); print("SPACE:",state()); S("bz2",None,1300)
R(["set %s._clock.T 24"%M,"wait .6"]); key(SC["v"]); time.sleep(.8); print("V:",state(),more()); S("bz3",None,1300)
R(["set %s._clock.T 3"%M,"wait .8"]); S("bz4",None,1300); print("free 3 s",state()); R(["set %s._clock.T 24"%M,"wait .8"]); S("bz5",None,1300)
key(SC["v"]); time.sleep(.8); print("V:",state(),more())
grid(["bz0","bz1","bz2","bz3","bz4","bz5"],"bz",2,900); print(log(p,"rror|xception"))
