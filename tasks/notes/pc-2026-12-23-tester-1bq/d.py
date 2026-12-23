from t import *
HOLD="BepInEx_Manager OverlayPlugin._host._modules"
def cr(n,box,w=640):
    """crop of an 1100-wide shot n (coords of 1100w; retaken at full size)"""
    k=1920/1100.; S(n,crop=tuple(int(a*k) for a in box),w=w)
def tab(t): R(["tab "+t,"wait .5"])
def CR(n,w=420): cr(n,(20,40,260,620),w)
def away(): I.point_at(1500,600); time.sleep(.25)
def cc(x,y,n=None,w=420):
    """click at a place of a C() crop"""
    u(20+x*240./420,40+y*240./420); time.sleep(.3)
    if n: CR(n,w)
def wheel(n):
    """n notches down (negative = up) at the pointer"""
    safe()
    for _ in range(abs(n)): I.mouse(0,0,(-120 if n>0 else 120)&0xffffffff,0x800); time.sleep(.05)
    time.sleep(.3)
def cann(): return G("static:TheForest.Utils.Scene MutantControler.activeCannibals.Count")
def watch_go(pat="Replay camera: on|Replay camera: playing|not started",t=30):
    p=pos(); u(915,585); ok=W_(p,pat,t); return p
