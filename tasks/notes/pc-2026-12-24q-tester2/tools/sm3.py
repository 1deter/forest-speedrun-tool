from sm import *
tag=[a for a in A0 if a!="x"][0]; b0=bag(tag="before"); s0=own(state(tag+"_l0")); t_=float(state(tag+"_l0")["time"][0])
m=mark(); load(); b1=bag(tag="loaded"); s=state(tag+"_l1"); snap(tag+"_load"); diff(tag+"_pre",tag+"_load"); print(" at the save's end",s0,"\n loaded",own(s)); R("shot %s_load"%tag); shot(tag+"_load"); sheet([tag+"_load"],tag+"_load.jpg",900,1); since(m,"xception|not all|not put back")
