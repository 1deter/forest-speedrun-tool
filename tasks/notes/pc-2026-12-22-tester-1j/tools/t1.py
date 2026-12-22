from h import *
C=(900,400,2450,1250)
def sh(n): S(n,C,w=640,wait=.05)
cl(570,232); time.sleep(.5); sh("a0")
cl(805,454); time.sleep(.6); S("a1",w=900); key(ENT); time.sleep(1); sh("a2")
p=os.path.getsize(q.LOG)
print(R(["set BepInEx_Manager OverlayPlugin._host._modules[upload]._enabled.Value true"])[:160]); t0=time.time()
for k in range(8): sh("b%d"%k); print(k,round(time.time()-t0,1)); time.sleep(.6)
print("\n".join(log(p,"pload|ite|xception|ommunity")[-14:]))
