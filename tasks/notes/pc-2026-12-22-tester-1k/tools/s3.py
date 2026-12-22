from wt import *
import k1
z.PRE="u"; cells=k1.cells
R(["set %s._onlyPressed.Value false"%k1.IN,"set %s._namesCfg.Value true"%k1.IN]); 
watch(hold=1.2)
for _ in range(3): key("2F")
key("39"); time.sleep(.3); st("paused free"); a=cells(); print("paused",a); p0=G("camera Transform.position")
for lab,ks in(("W",["11"]),("SHIFT+S",["2A","1F"]),("TAB",["0F"]),("CTRL",["1D"]),("D",["20"])):
    for x in ks: dn(x)
    time.sleep(.35); b=cells(); (lab=="W") and st("held W")
    for x in ks: up(x)
    print("held",lab,"SAME" if a==b else ("DIFF",b))
for f,l in((2,"M1"),(8,"M2")):
    front(); I.mouse(0,0,0,f); time.sleep(.35); b=cells(); I.mouse(0,0,0,f*2); print("held",l,"SAME" if a==b else ("DIFF",b)); time.sleep(.2)
print("cam",p0,G("camera Transform.position"))
key("39"); dn("0F"); seen=set()
for _ in range(10): seen.update(cells()[:-1]); time.sleep(.2)
up("0F"); print("playing with TAB held, lit:",sorted(x for x in seen if x!="unused:")[:20])
key(ESC); time.sleep(1.8); st("after")
for l,x in(("W","11"),("SHIFT","2A"),("CTRL","1D")): dn(x); time.sleep(.3); c=cells(); up(x); print("live",l,c[:c.index("unused:")])
front(); I.mouse(0,0,0,2); time.sleep(.3); c=cells(); I.mouse(0,0,0,4); print("live M1",c[:c.index("unused:")]); sheet(3)
