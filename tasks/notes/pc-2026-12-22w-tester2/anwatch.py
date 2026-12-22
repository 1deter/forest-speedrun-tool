"""anwatch.py <n> <run> <out> <t...>: WATCH a run, logged; shots at the given replay times"""
import b,sys
n,run,out=sys.argv[1:4]; T=[float(x) for x in sys.argv[4:]]; P="call static:RD"+n
L=["restart s-16a000000001","wait 1.5",P+"Tr Play C:/ForestCopies/t20/out/%s.txt"%out,P+"Rep Watch C:/ForestCopies/t20/runs/%s.run s-16a000000001"%run]
L+=["wait 1",P+"Tr Lefts"]
t=1.0
for i,x in enumerate(T): L+=["wait %.2f"%(x-t),"shot w%d"%i]; t=x
L+=[P+"Rep State",P+"Tr Lefts",P+"Tr Stop",P+"Rep Stop","wait 1","player"]
b.show(b.run("\n".join(L),75))
