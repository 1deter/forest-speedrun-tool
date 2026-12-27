exec(open("C:/ForestCopies/t90/c8h.py").read())
pieces=lambda:[l for l in left() if "xplod" in l]
say=lambda t: print(t,"in cave",IN(),"crates",crates(at),"in the world",world(),"flares near",sum("Flare" in p[0] for p in picks(at,6)),"pieces",pieces(),flush=True)
run("restore e2e-t90-C7","wait 4"); say("quick load"); stand(); shot("I1")
for l in said(m,"crates:"): i=0; print(re.findall(r"crates: [^|,]*,[^|,]*,[^|]*","".join(x for x in LOG.read_bytes()[m:].decode("utf-8","replace").splitlines() if "crates:" in x))[-1:])
click(); time.sleep(1.3); say("broken again"); shot("I2")
t=time.time(); run("restore e2e-t90-C7 load","wait 2"); print("full load %.0f s"%(time.time()-t)); say("full load"); run("set static:Cheats GodMode true","set static:Cheats NoEnemies true"); stand(); shot("I3")
print("\n".join(said(m,"Destroying","xception","CrateKeeper"))); sheet("I1","I2","I3")
