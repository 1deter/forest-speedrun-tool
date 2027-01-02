g.run("restart e2e-s29-far","wait 1",timeout=200,errors_ok=True) # the gate stands again in the own game or not: what is drawn says
g.run("tp %g %g %g 90"%MIDB,"wait 1"); drawn("own",674.4,-697)
A=OO["at"]; S.show(r,"e2e-s29-far"); S.view(r,"FirstPerson")
for n,t in (("re0",A["g0"]["t"]),("re-before",B3["broke"][0]-0.15),("re-after",B3["broke"][0]+0.25),("re1",A["g1"]["t"]),("re7",A["g7"]["t"])):
    g.run(*S.stand(r,t)); g.run("wait 0.4"); drawn(n,674.4,-697); r.shot("s3-"+n)
x.leave(r); show(DR)
N_=["run-g0","s3-re0","run-g1","s3-re1","run-g7","s3-re7"]; a=[Image.open(r.folder/(n+".png")).convert("RGB") for n in N_]; W0,H0=a[0].size
o=Image.new("RGB",(1200,1014)); [o.paste(i.crop((int(W0*.25),int(H0*.25),int(W0*.75),int(H0*.75))).resize((600,338)),(k%2*600,k//2*338)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s29-s.jpg",quality=85)
