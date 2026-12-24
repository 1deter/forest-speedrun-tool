from z import *
RD=lambda n:["call static:Mt2 To %s/%s.txt Bag"%(O,n)]
def rdb(n):
    s=open(O+"/%s.txt"%n).read().split(" ; "); o={}
    for x in s[1:-1]: a=x.split("|"); o.setdefault((a[1],a[2]),[]).append((round(float(a[0][5:]),2),round(float(a[3][4:]),2),a[4],a[5]))
    return float(s[0].split()[1]),{k:sorted(v) for k,v in o.items()},s[-1]
def one(play_s=3,mid=None,pause=False,more=0):
    """expected: the replay's time does not count, so left at ESC + d = left at WATCH - d"""
    R("call %s %s._timer.SelectComparison Best"%(P,M)); m=mark(); R(*RD("ba"),"call %s %s.ToggleReplayCamera"%(P,M))
    for _ in range(50):
        if on(): break
        time.sleep(.2)
    print("   on",on())
    if mid: mid()
    if pause: play(True)
    time.sleep(play_s); r=bag(tag="replay"); R("call %s %s.ToggleReplayCamera"%(P,M),*RD("bb"),"wait 3",*RD("bc")); a,b,c=rdb("ba"),rdb("bb"),rdb("bc")
    print("   WATCH",a); print("   ESC  ",b); bagcmp((b[0],a[1],""),b); bagcmp((b[0],a[1],""),c); since(m,"piece|meat|clock|xception"); return a,b
LI="call static:TheForest.Utils.LocalPlayer Inventory."
if __name__=="__main__":
    w=A0[0]
    if w=="switch": recm(); one(2,lambda:(time.sleep(1),R('call %s OverlayPlugin._host._modules[commandline].Execute "compare last" true'%P,"wait 2"),print("switched, on",on(),"length",g(C+".Duration"))))
    if w=="hand": R(LI+"Equip 123 false","wait 2","shot hand"); shot("hand"); one(3); R("wait 1","shot hand2"); shot("hand2"); print("in hand",z(LI+"HasInSlot 1 123",show=False)); sheet(["hand","hand2"],"hand.jpg")
    if w=="old":
        t_,o,_=bag(False); lf=o[("123","Fresh")][0][0]; z("call static:Mt2 Older 123 9 %.2f"%(lf-20)); bag(tag="20 s left"); one(60,pause=True); time.sleep(12); bag(tag="ESC+15"); time.sleep(4); bag(tag="ESC+20")
