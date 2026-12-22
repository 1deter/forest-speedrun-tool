from wt import *
import subprocess
TOD="static:TheForestAtmosphere Instance.TimeOfDay"
def lev(n):
    im=Image.open(os.path.join(SH,n+".jpg")).convert("L").crop((0,40,560,300)); d=sorted(im.getdata()); k=len(d); return "p5 %d p25 %d med %d p95 %d clipped %.1f%%"%(d[k//20],d[k//4],d[k//2],d[k*19//20],100.*sum(1 for v in d if v>=250)/k)
def matrix(tag):
    ns=[]
    R(["set %s._brightOn false"%M,"wait 1"])
    for l in("off",0,20,60,100,"off2"):
        if str(l).startswith("off"): R(["set %s._brightOn false"%M,"wait .4"])
        else: R(["set %s._brightLevel %s"%(M,l),"set %s._brightCfg.Value %s"%(M,l),"set %s._brightOn true"%M,"wait .5"])
        n="b-%s-%s"%(tag,l); S(n,w=640,wait=.05); ns.append(n); print(tag,l,lev(n))
    return ns
if __name__=="__main__":
    print(G(TOD)); ns=[]
    R(["tp 428 78.48 -4 90","wait 2.5","set %s 330"%TOD,"wait .5"]); print(G("camera Transform.eulerAngles")); ns+=matrix("day")
    R(["set %s 180"%TOD,"wait .5"]); ns+=matrix("night"); R(["set %s 330"%TOD])
    R(["restart s-3a58ac22f1ef","wait 3"]); ns+=matrix("cave")
    subprocess.run([sys.executable,"sh.py","b_all","6","420"]+ns)
