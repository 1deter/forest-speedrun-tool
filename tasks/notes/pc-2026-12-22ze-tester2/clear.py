import b
for s in "81265347":
    L=["select s-28a00000000"+s,"restart s-28a00000000"+s,"waitidle 20","wait 1","call static:RD306Li Line ref C:/ForestCopies/t28/out/new%s.txt"%s]
    for c,r in b.run("\n".join(L),30):
        if "Li " in c: print(s," ".join(r).split("returned")[-1][:260])
