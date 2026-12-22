"""w2.py inv|book ... : WATCH of the enemy run with it open, spear and rebreather on, before and after"""
import sys; ARGV=list(sys.argv); src=open("w1.py").read().split("made=[]")[0]; exec(src)
TAGP=ARGV[1]
for a in ARGV[2:]:
    print("=====",a); R(["restart zzzn","wait 5"]); put(); live("before"); info("before"); q0=pos(); key({"inv":"0F","book":"21"}[a]); time.sleep(2); print("  view",G("%s Inventory.CurrentView"%LP)); sh("v")
    p=w("zzt119w",2.5); sh("w"); print("  watching: view",G("%s Inventory.CurrentView"%LP),"god",G("static:Cheats GodMode")); key(ESC); time.sleep(3.5); fin("after "+a,p); print("  lock",G("static:UnityEngine.Cursor lockState")); a0=P(); dn("11"); time.sleep(.5); up("11"); print("  walks",a0,P())
subprocess.run([sys.executable,"sh.py",TAGP+"_all","3","640"]+ns)
