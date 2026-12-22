from ax import *
import json
ns=[]; HE="static:ForestOverlay.Game.ReplayEnemies"
def sh(n): S(n,w=960,wait=.05); ns.append(n)
def leave(way,hold,tag):
    print("==",way,hold); 
    if way!="end" or 1: R(["restart zzt119w","wait 1.2"]); 
    spear(); god=G("static:Cheats GodMode")
    if way=="godoff": R(["set static:Cheats GodMode false"])
    p=start("zzt119w",207,hold,hold>2); 
    if hold>2: sh(tag+"w")
    w=way
    if w=="esc": key(ESC)
    elif w=="goto": print("  go:",R(["go zzt73"])[-160:].replace("\n"," "))
    elif w=="restart": key(F2); time.sleep(.4); S(tag+"m",w=960,wait=.05); ck(871,506)
    elif w=="end": pass
    time.sleep(2.2)
    if OPEN()=="True": key(F2); time.sleep(.3)
    live("after "+way,1.5); print("  hidden held",G(HE+" _held")); sh(tag+"e"); print("  "+"\n  ".join(x[:170] for x in log(p,"actors: (live|the replay|a state)|breaks:|Replay camera: (on|off|put back|hands)|xception")))
for a in sys.argv[2:]:
    w,h=a.split(":"); leave(w,float(h),"%s-%s%s"%(sys.argv[1],w,h.replace(".","")))
subprocess.run([sys.executable,"sh.py",sys.argv[1]+"_all","4","460"]+ns)
