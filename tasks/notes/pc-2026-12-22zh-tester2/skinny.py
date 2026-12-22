"""skinny.py <n>: the game's own surface cannibals: roster, capture, restore, roster; short lines"""
import b,sys,re,os
n=sys.argv[1]; P="call static:RD"+n; F=r"C:\ForestCopies\t31\out\roster.txt"
def ros(tag,d=120):
    a=os.path.getsize(F); r=b.run(P+"Kd Roster %d\n"%d+P+"En Count",40); t=open(F,encoding="utf-8").read()[0:]; t=t[t.rstrip().rstrip("-").rstrip().rfind("\n--\n")+4:]
    print("==",tag,re.findall(r"(active(?:Cannibals|SkinnyCannibals|WorldCannibals|InstantSpawnedCannibals) \d+)"," ".join(r[1][1])))
    for l in t.splitlines():
        m=re.search(r"^\d+ (\w+)\S*(#\S+) d (\d+) at \S+ lists \[(.*?)\] type (\w+) hp (\S+) storeSkinny (\w+).*?scale (\S+) speed (\S+).*?skinnyBool (\S+)",l)
        if m: print("  "," ".join(m.groups()))
if sys.argv[2]=="find": b.run(P+"Kd Roster 9999",30)
else:
    x,z=sys.argv[3:5]; b.run("tp %s %s %s 0\nwait 8"%(x,sys.argv[5],z),40); ros("before")
    for how in sys.argv[2].split(","):
        if how=="cap": b.run("capture skq2\nwaitidle 30\nwait 1\nshot sk_cap",50)
        else: b.run(("restore skq2 load" if how=="full" else how+" skq2")+"\nwaitidle 60\nwait 6\nshot sk_"+how,100); ros(how)
