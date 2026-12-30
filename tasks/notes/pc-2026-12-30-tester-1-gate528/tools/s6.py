# step 6: loads, a timed spot with real W and R, WATCH, ESC. round's game is open in slot 1
exec(open("C:/ForestCopies/t101/c.py").read())
P3=lambda q: tuple(float(v) for v in P.search(run("get "+q)[0].lines[0]).groups())
def rk(*k):
    q=subprocess.run([sys.executable,"scripts/sendinput.py","key",*map(str,k)],capture_output=True,text=True)
    if q.returncode: print("KEY",k,(q.stdout+q.stderr)[-200:])
m=mark(); pos=lambda: re.search(r"\(.*?\)",run("get player Transform.position")[0].lines[0])[0]
run("tp 428 78.4 -4 0","wait 2"); a=pos(); run("capture e2e-t101-x","wait 1")
for kind,cmd in(("quick","restore e2e-t101-x"),("full","restore e2e-t101-x load"),("quick2","restore e2e-t101-x")):
    run("tp 440 80 -20 0","wait 1"); t=time.time(); x=run(cmd,"wait 2"); mm=mark()
    if kind=="full":
        e=time.time()+60
        while not said(m,"Load ") and time.time()<e: time.sleep(1)
        time.sleep(3)
    print(kind,"%.0f s"%(time.time()-t),x[0].error,"captured",a,"now",pos()); shot(kind)
sid=" ".join(run("newspot e2e-t101-spot")[0].lines); print(sid); sid=re.search(r"s-[\w-]+",sid)[0]; b=P3("player Transform.position")
print(run("tp %.2f %.2f %.2f 0"%(b[0],b[1]+1,b[2]+14),"wait 1","setend")[2].lines)
run("restart "+sid,"wait 2.5"); rk("0.3","11","4.5"); time.sleep(1); shot("fin1"); rk("0.3","13","0.1"); time.sleep(2.5); shot("after-r"); rk("0.2","11","4.5"); time.sleep(1); shot("fin2")
rk("0.3","43","0.1"); time.sleep(2.5); shot("watch"); time.sleep(1); rk("0.3","01","0.1"); time.sleep(1.5); shot("esc")
time.sleep(2.2)
for l in said(m,"Load ","in place: done","inish","Replay start","xception","[Error","[Warning"): print("LOG",l[:260])
run("delspot"); sheet("quick","full","quick2","fin1","after-r","fin2","watch","esc")
