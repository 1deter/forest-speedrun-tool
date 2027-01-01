# the captured state with one member of the sleeping family of a kind its spawner never makes: it can't come back
import shutil
SS=e2e.CONFIG/"savestates"
for p in (SS/(SID+"-src.fosave"),SS/"segments"/(SID+".fosave")):
    shutil.copyfile(str(p),str(p)+".whole"); d=p.read_bytes(); n=d.count(b"mutant_male/0@529.1"); show(p.name,n,len(d)); p.write_bytes(d.replace(b"mutant_male/0@529.1",b"mutant_male/9@529.1"))
g.run("restore %s-src load"%SID,timeout=300); g.run("wait 1")
go(SID,"x1-full",poke=60,picw=True,picr=True)
