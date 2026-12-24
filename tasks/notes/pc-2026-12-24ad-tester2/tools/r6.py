from r5 import *
y=gy(650,Z); sp="650 %.2f -693 270 0"%(y+2.35); bx=lambda x:"box %.2f %.2f -693 0.2 20 20"%(x,y)
def cps(n,a=647.5,b=635): return "\n".join("check    = %s\nsplit    = %s"%(bx(a-(a-b)*i/(n-1)),nm) for i,nm in enumerate(NM[:n]))
NM=["Drop","Yacht","Cave 2 entrance","Keycard door","Lab hall"]+["Split %d of the long list"%i for i in range(6,23)]
def make(): spot("r6a",sp,"event first-input",bx(638)); spot("r6b",sp,"event first-input",bx(633.5),cps(5)); spot("r6c",sp,"event first-input",bx(633.5),cps(22))
def ride(i,stall=0,first=.5,abort=False,total=6):
    """one run of a spot; stall s standing after the first bit; ends by itself"""
    R("release all","tab close","restart "+i,"waitidle 10","wait .3"); m=mark()
    R("axis Vertical 1 %s"%first,"wait %s"%(first+.05)) if stall else None
    if stall: R("wait %s"%stall)
    if abort: R("axis Vertical 1 1.2","wait 1.6"); return m
    R("axis Vertical 1 3.6","wait 3.4","release all","wait .3"); print("  ",i,g(M+"._timer.Status"),flush=True); return m
