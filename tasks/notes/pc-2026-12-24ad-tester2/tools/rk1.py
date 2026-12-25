from rk import *
front(); R("release all","tab close","select r5in"); bind("goToSpot","E"); m=mark()
try:
    R("restart r5in","waitidle 10")
    for k in range(5):
        r=with_keys([(0,"W",1),(.5,"E",1),(.56,"E",0),(1.6,"W",0)],samp(70),.45); verdict("W held, E %d"%k,rd(r),state()); time.sleep(.3)
    for k in range(3):
        r=with_keys([(0,"W",1),(0,"A",1),(0,"SH",1),(.5,"E",1),(.56,"E",0),(1.6,"W",0),(1.6,"A",0),(1.6,"SH",0)],samp(70),.45); verdict("W A Shift, E %d"%k,rd(r),state()); time.sleep(.3)
    r=with_keys([(0,"E",1),(1.0,"E",0)],samp(70),0); verdict("E alone 1 s",rd(r),state()); time.sleep(.3); print("  after letting E go:",state())
    r=with_keys([(0,"SP",1),(.3,"E",1),(.36,"E",0),(1.3,"SP",0)],samp(70),.25); verdict("Space held, E",rd(r),state()); time.sleep(.2); print("  after letting Space go:",state())
    r=with_keys([(0,"W",1),(.1,"W",0)],samp(30),0); verdict("then W tapped",rd(r),state())
finally: up()
since(m,"hold ended|held after|xception|restart")
