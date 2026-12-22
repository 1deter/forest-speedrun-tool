from g import *
r=rect(); k=(r[2]-r[0])/960.
key("13"); time.sleep(3.5); key("3C"); time.sleep(.6); grab("q9",640)
if "nosel" not in sys.argv: click(630*k,207*k); time.sleep(.4)
grab("q8",640); click(800*k,510*k); t=time.time()
while time.time()-t<5 and not log(P0,"Replay camera: on"): time.sleep(.05)
time.sleep(2); grab("q0",640); key("3C"); time.sleep(.6); grab("q1",640); click(883*k,511*k); time.sleep(3); grab("q2",640); move(16,60,0,.01); time.sleep(.4); grab("q3",640)
print("\n".join(log(P0,"zzrel|xception|rror|Replay|live|spawn")))
