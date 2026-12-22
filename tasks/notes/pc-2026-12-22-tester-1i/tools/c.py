"""c.py <prefix> x,y|key:ESC|key:ENT|txt:..|w:sec|b:<bridge line> ...: does each at 960-wide shot coordinates, a shot after each click/key; sheet at the end"""
from h import *
import subprocess
def main():
    pre=sys.argv[1]; W_=int(G("static:UnityEngine.Screen width")); k=W_/float(os.environ.get("CW","960")); n=0; names=[]; p=os.path.getsize(q.LOG)
    for a in sys.argv[2:]:
        if a.startswith("w:"): time.sleep(float(a[2:])); continue
        if a.startswith("b:"): print(R([a[2:]])[-200:].strip()); 
        elif a.startswith("key:"): key({"ESC":ESC,"ENT":ENT}.get(a[4:],a[4:]))
        elif a.startswith("wh:"): front(); [ (I.mouse(0,0,120 if int(a[3:])>0 else -120,0x800),time.sleep(.06)) for _ in range(abs(int(a[3:])))]
        elif a.startswith("mv:"): x,y=a[3:].split(","); front(); I.point_at(int(float(x)*k),int(float(y)*k))
        elif a.startswith("txt:"): typ(a[4:]); 
        elif a.startswith("rc:"): x,y=a[3:].split(","); click(int(float(x)*k),int(float(y)*k),"right")
        else: x,y=a.split(","); click(int(float(x)*k),int(float(y)*k))
        time.sleep(.35); nm="%s%d"%(pre,n); S(nm,w=960,wait=.05); names.append(nm); n+=1
    cols=int(os.environ.get("COLS","2")); subprocess.run([sys.executable,"sh.py",pre+"_all",str(cols),os.environ.get("SW","640")]+names)
    print("\n".join(log(p,os.environ.get("PAT","xception|Error|pload|ebsite"))[-10:]))
if __name__=="__main__": main()
