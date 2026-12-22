exec(open("wr.py").read().split("for i,h in enum")[0])
TM=lambda: G("static:UnityEngine.Time timeScale")
def st(l): print("%-26s scale %s view %s cam %s"%(l,TM(),G("%s Inventory.CurrentView"%LP),(log(p,"Replay camera: (on|off)") or ["-"])[-1][:40]),H(),flush=True)

if TM()=="0": key(ESC); time.sleep(.6)
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","tab close","wait .5"]); st("start")
for i,h in enumerate((0.0,0.03,0.08)):
    TAG="wq%d"%i; put(); p=pos(); key(F2); time.sleep(.6); R(["select zzt73","tab practice","wait .4"]); has_watch() or ck(700,207); time.sleep(.3); assert has_watch(); 
    front(); I.point_at(1600,1020); time.sleep(.08); I.mouse(0,0,0,2); time.sleep(.05); I.mouse(0,0,0,4); time.sleep(h); key(ESC); time.sleep(1.5); st("ESC %.2f after click"%h); sh("a"); 
    n=0
    while TM()=="0" or not log(p,"Replay camera: off"):
        key(ESC); time.sleep(.7); n+=1; st(" ESC again %d"%n); sh("b%d"%n)
        if n>3: break
    time.sleep(1.2); st("end")
subprocess.run([sys.executable,"sh.py","wq_all","4","420"]+ns)
