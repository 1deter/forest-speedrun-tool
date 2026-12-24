import b,re,wp
b.run("\n".join(["call static:RD524Rep Stop","tp 862.7 125.2 -889.6 180","wait 3"]),30)
t=" ".join(x for _,l in b.run("type PickUp 12 max=5",20) for x in l); print(t[:500])
h=re.findall(r"#-?\d+",t)
if h:
    i=" ".join(x for _,l in b.run("get %s PickUp._itemId"%h[0],20) for x in l); print(i); n=re.search(r"= (\d+)",i)[1]
    O="C:/ForestCopies/x3/out/pick.txt"; V="call static:RD524Iv "
    L=["shot pk0",V+"On %s %s"%(O,n),"wait 0.3",V+"Mark E","press Take 4","wait 0.4","shot pk1","wait 1.5","shot pk2",V+"Mark G","press Drop 4","wait 2","shot pk3","wait 3",V+"Off"]
    for c,r in b.run("\n".join(L),30):
        if "rror" in " ".join(r): print(c,r)
    print(open(O).read()[:3000])
