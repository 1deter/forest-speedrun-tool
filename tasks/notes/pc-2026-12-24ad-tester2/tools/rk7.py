from rk2 import *
bind("restartCheckpoint","E"); front(); R("set %s %s._cpCapture.Value true"%(P,M),"tab close"); m=mark()
try:
    R("restart r5c","waitidle 10"); keys([(0,"W",1),(.1,"W",0)]); time.sleep(.2)
    for nm,rel in (("held 2.5 s",2.5),("held again",2.5)):
        r=with_keys([(0,"W",1),(.3,"E",1),(.36,"E",0),(rel,"W",0)],samp3(75),.2); s=rd3(r); print(nm,s[::6],flush=True); time.sleep(.3)
finally: up(); bind("restartCheckpoint","None"); R("set %s %s._cpCapture.Value false"%(P,M))
since(m,"xception|hold ended|held after|resumed")
