from k1 import *
import z; z.PRE="l"
def seq(hold):
    key("13"); time.sleep(.1)
    for k in hold: dn(k)
    out=[]
    for _ in range(22): out.append(tuple(cells())); time.sleep(.25)
    for k in hold: up(k)
    s=set(x for o in out for x in o[:o.index("unused:")]); return s
key("39"); time.sleep(.2)   # play on
print("lit while playing, no live key", sorted(seq([])))
print("lit with TAB, CTRL held live", sorted(seq(["0F","1D"])))
st("playing"); 
key(ESC); time.sleep(1.5); st("after replay"); print("live none",cells())
for l,k in(("W","11"),("SHIFT","2A"),("CTRL","1D")):
    dn(k); time.sleep(.3); c=cells(); (l=="W") and st("live W"); up(k); print("live",l,c)
front(); I.mouse(0,0,0,2); time.sleep(.3); print("live M1",cells()); I.mouse(0,0,0,4); time.sleep(.8); print("none",cells()); sheet(3)
