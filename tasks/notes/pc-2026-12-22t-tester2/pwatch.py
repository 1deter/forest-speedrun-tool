import b,sys
P="call static:RD%s"%sys.argv[1]; F=P+"Pan Find 39.47 82.01 668.9"; D=P+"Pan Desc"
def chk(n): return ["echo == "+n,F,D,P+"Pan Lamp 37 84 671 1.5","shot "+n]
L=["restart s-17a000000001","wait 1",P+"Rep Watch C:/ForestCopies/t17/runs/panel.run s-17a000000001","wait 2","wait 0.5",P+"Rep View FirstPerson"]+chk("r0")+[P+"Rep State","wait 2.6"]+chk("r1")+[P+"Rep Seek 2","wait 0.4"]+chk("r2")+["wait 3"]+chk("r3")+["wait 4",P+"Rep State"]+chk("r4")+[P+"Rep Stop","wait 1.5"]+chk("r5")+["restart s-17a000000001","wait 1.5"]+chk("r6")
for c,r in b.run("\n".join(L),110):
    r=[x[:330] for x in r if not x.startswith("ok (") and "screenshot" not in x]
    if c.startswith(("echo ==","call","restart")) and "Lamp" not in c: print(c[-50:],"|"," / ".join(r))
