from rk2 import *
y=gy(X,Z); sp="%s %.2f -693 270 0"%(X,y+2.1); b=lambda x:"box %s 74 -693 3 60 60"%x
spot("r5c",sp,"event first-input",b(225),"check    = %s\nsplit    = One"%b(243)); front(); R("release all","tab close","select r5c"); m=mark()
bind("restartCheckpoint","E"); bind("goToSpot","F7")
try:
    for nm,rel in (("held",3.2),("let go 20 ms after",2.02),("let go 40 ms before",1.96)):
        R("restart r5c","waitidle 10","wait .2"); r=with_keys([(0,"W",1),(2.0,"E",1),(2.06,"E",0),(rel,"W",0)],samp3(60),1.85); s=rd3(r); print(nm,s[::6],flush=True)
        time.sleep(.2); r=with_keys([(0,"W",1),(.25,"W",0)],samp3(18),0); s=rd3(r); print("   then a tap of W:",s[0],"->",s[-1],flush=True)
    # out of WATCH with a key down, from the wait
    R("select r5a","restart r5a","waitidle 10","wait .3")
    for k,(hold,after) in enumerate(((.0,.02),(.0,.1),(.0,.3),(.05,.02))):
        R("restart r5a","waitidle 10","wait .3"); keys([(0,"F9",1),(.06,"F9",0)]); time.sleep(1.5); print("watch on",on(),flush=True)
        if not on(): R("call %s %s.ToggleReplayCamera"%(P,M),"wait 1.5"); print("   by the bridge",on())
        r=with_keys([(0,"W",1),(.3,"ESC",1),(.36,"ESC",0),(.3+after,"W",0)],samp3(50),.2); s=rd3(r); print("ESC with W down, let go %d ms after:"%(after*1000),s[0],s[-1],"cam",on(),flush=True); R("shot w%d"%k)
finally: up()
since(m,"xception|hold ended|held after|checkpoint")
