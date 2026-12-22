from h import *
RT_="BepInEx_Manager OverlayPlugin._host._modules[runtimer]"
def pos(x,y): R(["set %s._panelX.Value %s"%(RT_,x),"set %s._panelY.Value %s"%(RT_,y)])
C=(20,560,780,1080)
def crop(n,c=C,pre=()): S(n,c,w=760,wait=.25,pre=pre)
if __name__=="__main__":
    print(R(["get %s._panelX.Value"%RT_])[:300])
    pos(60,600); R(["tp 851 87.0 619.3 90"]); 
    for look in("PANEL","COMPACT"):
        for b in (0,50,86):
            t=R(["setting edit.timer.look "+look,"setting edit.timer.backdrop %d"%b,"wait .8"]); 
            if "error" in t: print(t)
            crop("%s%d"%(look[0],b))
    R(["setting edit.timer.look CLOCK"]); crop("K86"); R(["setting edit.timer.backdrop 0"]); crop("K0"); S("full",w=1300)
    print(R(["get %s._panelOpacity.Value"%RT_,"get %s._compactOpacity.Value"%RT_,"setting edit.timer"]) [:600])
