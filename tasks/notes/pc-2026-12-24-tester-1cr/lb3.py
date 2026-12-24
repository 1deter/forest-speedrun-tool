from dg import *
R(["set %s._showLinesCfg.Value true"%M,"set %s._clock.T 18"%M,"wait .6"])
def lab(a,n):
    RES(*a); pt(a[0]*.5,a[1]*.75); time.sleep(.3); S(n,None,1600,.1); c=int(nums(G(M+"._labelCount"))[0]); print(a,"count",c,"S",G(M+"._labelS"),"font",G(M+"._labelStyle.fontSize"),[G(M+"._labelText[%d].text"%i)[:30] for i in range(min(c,6))])
lab((2560,1440),"lb1440"); lab((1920,1080),"lb1080"); lab((1366,768),"lb768")
grid(["lb1440","lb1080"],"LB",2,1000)
