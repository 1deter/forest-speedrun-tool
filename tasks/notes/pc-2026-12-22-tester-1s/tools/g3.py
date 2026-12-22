from g import *
key("13"); time.sleep(4); 
t=time.time(); key("11",.1); move(16,60,0,.01)
while time.time()-t<7: n="L%03d"%round((time.time()-t)*100); grab(n,640); time.sleep(.35)
move(16,-60,0,.01); key("11",3.2); grab("Lfin",640)
print("\n".join(log(P0,"zzrel|xception|rror|actors|pload")))
