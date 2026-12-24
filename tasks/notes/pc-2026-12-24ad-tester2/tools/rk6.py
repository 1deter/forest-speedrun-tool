from rk2 import *
bind("restartCheckpoint","E"); front(); R("set %s %s._cpCapture.Value true"%(P,M),"tab close","select r5c"); m=mark()
print("cp states",g(M+"._cpCapture.Value"))
try:
    # a first run through the checkpoint, so it has a state
    R("restart r5c","waitidle 10"); keys([(0,"W",1),(1.4,"W",0)]); time.sleep(2.5); R("waitidle 20")
    for nm,rel in (("held",2.4),("let go 20 ms after",.32),("let go 100 ms after",.4),("let go before",.27)):
        r=with_keys([(0,"W",1),(.3,"E",1),(.36,"E",0),(rel,"W",0)],samp3(75),.2); s=rd3(r); print(nm,s[::7],flush=True); time.sleep(.3)
        r=with_keys([(0,"W",1),(.25,"W",0)],samp3(18),0); s=rd3(r); print("   then a tap of W:",s[0],"->",s[-1],flush=True)
finally: up(); bind("restartCheckpoint","None"); R("set %s %s._cpCapture.Value false"%(P,M))
since(m,"xception|hold ended|held after|checkpoint")
