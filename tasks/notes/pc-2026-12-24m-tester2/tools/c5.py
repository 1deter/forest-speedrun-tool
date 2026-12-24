from z import *
Q=("ChocolateBar1 223 -692","ChocolateBar1 214 -684"); LST="224_-690_165_-625_209_-694"
slot_back("at250"); R("go zze","wait 5","select zze"); z("call static:Ty1 Take "+Q[0],"wait 1"); snap("i0"); plants("i0"); h=slot(); m=mark(); watch(); play(); time.sleep(13.5); print("T",T(),"cam",G.get("camera","Transform.position")); t0=time.time(); esc("wait .7","call static:Ty1 Take "+Q[1],"wait .1",*save_lines(h)); saved(t0); since(m,"plant"); snap("i1"); diff("i0","i1")
