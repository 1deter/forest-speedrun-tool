from wt import *
import subprocess
LOOKH=lambda: re.findall(r"\] (\d+)",R([q.HELD]))
def info(l): print("%-18s view %s open %s lock %s vis %s held %s pos %s"%(l,G("%s Inventory.CurrentView"%LP),OPEN(),G("static:UnityEngine.Cursor lockState"),G("static:UnityEngine.Cursor visible"),LOOKH(),P()),flush=True)
def case(tag,k,spot,row,hold=2.5):
    ns=[]; p=pos()
    def sh(l): n="%s-%s"%(tag,l); S(n,w=960,wait=.05); ns.append(n)
    if k: key(k); time.sleep(1.8)
    info(tag+" view"); sh("0view"); key(F2); time.sleep(.7); R(["select "+spot,"tab practice","wait .4"]); has_watch() or ck(700,row); time.sleep(.5); print("watch shown",has_watch()); sh("1pick"); ck(800,510); time.sleep(hold); info("watching"); sh("2watch")
    key(ESC); time.sleep(1.6); info("ended"); sh("3end"); time.sleep(1); info("1 s later")
    if OPEN()=="True": key(F2); time.sleep(.6)
    info("window closed"); sh("4closed"); L(p,"|nventory|Book|book|Hands|hands"); return ns
if __name__=="__main__":
    K={"inv":"0F","book":"21","none":None}; al=[]
    for a in sys.argv[1:]:
        v,s=a.split(":"); al+=case(v+"-"+s,K[v],{"zz":"zzt73","test":"s-3a58ac22f1ef"}[s],207)
    subprocess.run([sys.executable,"sh.py","w132_all","5","380"]+al)
