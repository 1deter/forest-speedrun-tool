import sys; A_=sys.argv[1:]; sys.argv=["x","none"]
from fa import *
def play(name,t0,t1,marks,jump=True):
    """plays t0..t1, flames written every .1 s, a shot at each mark (replay clock)"""
    R_(F+"Rec %s/%s.txt 0.1"%(OUT.as_posix(),name),*to(t0,"false")); 
    end=time.time()+(t1-t0)+6; n=[]; todo=list(marks)
    while time.time()<end:
        T=float(q("Clock").split()[-1])
        if todo and T>=todo[0]-.03: R_("shot %s_%d"%(name,len(n))); n.append((T,todo.pop(0))); 
        if T>=t1: break
        time.sleep(.04)
    R_(F+"Stop","set %s %s.Paused true"%(P,C),"wait .5","shot %s_paused"%name); print(name,"shots at",[a for a,b in n]); k=["%s_%d"%(name,i) for i in range(len(n))]+["%s_paused"%name]; shots(OUT,k); return k
