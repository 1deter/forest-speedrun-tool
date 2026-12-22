"""pw.py <how>:<open after s>:<open for s> ... : the window opened over a replay (or after a plain restart: plain), then closed; enemies after"""
import sys; ARGV=list(sys.argv); exec(open("w1.py").read().split("made=[]")[0]); TAGP="pw"
from bb import MC
def c(): return "/".join(re.findall(r"Count = (\d+)",R(["get %s%s.Count"%(MC,k) for k in("activeCannibals","activeBabies")])))
for a in ARGV[1:]:
    how,x,y=a.split(":"); R(["tab close","restart zzzn","wait 5"]); o=[c()]
    if how=="plain": p=pos(); R(["restart zzt119w"]); time.sleep(float(x))
    else: p=w("zzt119w",float(x))
    key(F2); time.sleep(.5)
    if how=="views": R(["tab settings","wait .3"]); click(702,190); time.sleep(.3)
    time.sleep(float(y)); o.append("open "+c())
    if how=="views": click(738,344); time.sleep(.3)
    key(F2); 
    for _ in range(5): o.append(c()); time.sleep(1)
    if how=="esc": key(ESC); o.append("esc"); time.sleep(1); o+=[c()]; time.sleep(3); o+=[c()]
    if how=="views": o.append("on"); key(F2); time.sleep(.4); R(["tab settings","wait .3"]); click(702,190); time.sleep(.3); click(738,344); time.sleep(.3); key(F2)
    print(a,o,[x[-60:] for x in log(p,"replay ended -|xception|nemyKeeper")],flush=True)
