from g1 import *
def A(c):
    if c=="Get": R(["call static:A12 GetF %s/get.txt"%OD]); return open(OD+"/get.txt").read()
    return R(["call static:A12 "+c]).split("returned",1)[-1].split("\n< #")[0].strip()[:1500]
def ats(kinds): r=A("On "+kinds); print("ON",r); return r
def frames(n,t=40):
    A("Zero"); T=time.time()
    while time.time()-T<t:
        time.sleep(1); g=A("Get"); m=int(re.search(r"frames (\d+)",g).group(1))
        if m>=n: break
    return g
def trace(f):
    A("Trace"); time.sleep(.6); A("Dump %s/%s.txt"%(OD,f)); return open(OD+"/%s.txt"%f).read()
VIEW=lambda v:R(["set %s._camView %s"%(PM,v),"wait .5"])
