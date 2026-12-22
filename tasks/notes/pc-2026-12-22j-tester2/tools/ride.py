"""ride.py <tag> <speed> <path x,y,z;..> [class] : rides, waits, prints the file"""
import sys,re,time,b,os
tag,sp,path=sys.argv[1:4]; c=sys.argv[4] if len(sys.argv)>4 else "RDa"
f="C:/ForestCopies/t3/%s.txt"%tag
b.show(b.run("call static:%s Ride %s %s %s"%(c,path,sp,f)))
for i in range(200):
    time.sleep(0.3); t=open(f).read()
    if re.search(r" (done|stopped) ",t): break
print("\n".join(re.sub(r"(Cave\w*_Props(\(loading\))? ?|CaveProps(\(loading\))? ?)+","<caves> ",l)[:260] for l in t.splitlines()))
