from endlib import *
m=marks("s12"); real(h,"key",0.2,"41",0.08); print(logwait(h,m[0],r"Run mode: attempt \d+ started",45)); time.sleep(0.5)
real(h,"key",0.2,"11",0.4); b=lab(h,0); a=marks("s12e"); take(h,b); pic("s12-end",(h,)); time.sleep(5); pic("s12-end2",(h,)); say(h,a[0],RX+"|Game event")
