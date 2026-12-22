"""two.py <n> <spot> <savestate|restart> <gap,gap>: NO replay: a restart of the spot, a quick load (or a second restart) `gap` s after it; live enemies before, and 10 s after"""
import b,sys,re
n,sp,s,gs=sys.argv[1:5]; P="call static:RD"+n
for g in gs.split(","):
    L=["restart "+sp,"waitidle 30","wait 6",P+"En Brief","restart "+sp,"waitidle 30","wait "+g,P+"En Brief","restore "+s if s!="restart" else "restart "+sp,"waitidle 30","wait 10",P+"En Brief"]
    x=[re.sub(r".*returned|, within.*","",r[0]) for c,r in b.run("\n".join(L),60) if "Brief" in c]; print("no replay",sp[-12:],s,"gap",g,"\n ","\n  ".join(x))
