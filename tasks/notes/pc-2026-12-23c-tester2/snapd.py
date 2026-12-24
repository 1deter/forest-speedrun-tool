"""snapd.py a b: difference of two Snap files, zones counted"""
import sys,re
A,B=[dict((re.match(r"(zone \S+ \d+|\w+ .*?(?= x?-?[\d.]+$))",l)[0],l.strip()) for l in open("../out/%s.txt"%f) if l.strip()) for f in sys.argv[1:3]]
z=[k for k in B if k.startswith("zone") and A.get(k)!=B[k]]; print("zones",sum(k.startswith("zone") for k in B),"changed",len(z))
for k in z[:12]:
    print("  was",A.get(k,"-")[:150]); print("  now",B[k][:150])
for k in sorted(set(A)|set(B)):
    if not k.startswith("zone") and A.get(k)!=B.get(k): print(A.get(k),"->",B.get(k))
