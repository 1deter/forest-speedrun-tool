exec(open("C:/ForestCopies/t99/rr.py").read())
m=mark(); pos=lambda: re.search(r"\(.*?\)",run("get player Transform.position")[0].lines[0])[0]
run("tp 428 78.4 -4 0","wait 2"); a=pos(); run("capture e2e-t99-x","wait 1")
for kind,cmd in(("quick","restore e2e-t99-x"),("full","restore e2e-t99-x load"),("quick2","restore e2e-t99-x")):
    run("tp 440 80 -20 0","wait 1"); t=time.time(); x=run(cmd,"wait 2"); 
    if kind=="full":
        e=time.time()+50
        while not said(m,"Load ") and time.time()<e: time.sleep(1)
        time.sleep(3)
    print(kind,"%.0f s"%(time.time()-t),x[0].error,"captured",a,"now",pos()); shot(kind)
time.sleep(2.2)
for l in said(m,"Load ","in place: done","xception","[Error","[Warning"): print("LOG",l[:200])
sheet("quick","full","quick2")
