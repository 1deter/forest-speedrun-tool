from z import *
R("go zze","wait 5","select zze"); snap("b2"); plants("b2"); h=slot(); m=mark(); watch(); seek(9.5); play(); time.sleep(6); print("T",T(),"cam",G.get("camera","Transform.position")); t0=time.time(); esc(*save_lines(h)); saved(t0); print("cam",on()); since(m); load(); time.sleep(6); snap("b3"); plants("b3"); diff("b2","b3"); pdiff("b2","b3")
