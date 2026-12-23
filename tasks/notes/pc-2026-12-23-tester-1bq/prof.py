from d import *
CR("k0")
def f(x,y):
    X,Y=(20+x*240./420)*1920/1100,(40+y*240./420)*1920/1100
    I.point_at(int(X),int(Y)); time.sleep(.045); I.mouse(0,0,0,2); time.sleep(.03); I.mouse(0,0,0,4); time.sleep(.045)
def op(): return {n:re.search(r"PanelOpacity = (\S+)",open(C+"/hud/%s.txt"%n).read()).group(1) for n in ("Default","Default copy")}
def cur(): return re.search(r"(?m)^PanelOpacity = (\S+)",open(os.path.join(os.path.dirname(C),"com.deter.forestoverlay.cfg"),encoding="utf-8").read()).group(1)
def rnd(x,wait=0):
    cc(330,84); time.sleep(.3); I.point_at(300,600); wheel(-30); front(); safe(); print("before",op(),cur())
    t=time.time(); f(x,229); 
    if wait: time.sleep(wait)
    f(330,895); f(75,295); dt=time.time()-t; time.sleep(1.2); print("switch %.2f s after the slider"%dt,op(),"now",cur())
p=pos()
key(ESC); time.sleep(.3); rnd(160,1.0)
print(L(p,"rofile")[-500:])
S("k1",w=900)
