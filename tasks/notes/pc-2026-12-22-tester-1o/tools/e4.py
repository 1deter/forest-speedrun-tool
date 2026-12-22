exec(open("wq.py").read().split("\nif TM()")[0]); from ax import *
ns=[]
for i,h in enumerate([float(a) for a in sys.argv[1:]]):
    TAG="e4%d"%i; R(["tab close","tp 820 87 640 45","wait 1.5"]); put(); a=(P(),H()); p=pos(); key(F2); time.sleep(.5); R(["select zzt73","tab practice","wait .3"]); has_watch() or ck(700,207); time.sleep(.3); assert has_watch()
    front(); I.point_at(1600,1020); time.sleep(.08); I.mouse(0,0,0,2); time.sleep(.05); I.mouse(0,0,0,4); time.sleep(h); key(ESC); time.sleep(2); 
    print("ESC %.2f"%h,"before",a,"after",P(),H(),"scale",TM(),"open",OPEN(),"view",G("%s Inventory.CurrentView"%LP)); sh("a"); print("   "+"\n   ".join(x[:180] for x in log(p,"Replay camera|xception|EscTrace")))
    if OPEN()=="True" or TM()=="0": key(ESC); time.sleep(.5)
subprocess.run([sys.executable,"sh.py","e4_all","3","560"]+ns)
