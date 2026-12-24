"""v1b.py: a run that turns a lot, then the three views (steps 1, 2)"""
from lt import *
if __name__=="__main__":
    def walk():
        dn("11")
        for k in range(4): move(14,70,0,.03); time.sleep(.3); move(8,-90,4,.03); time.sleep(.2)
        up("11")
    rec("zzcab",[(0,walk),(9,lambda:key("39")),(9.8,lambda:0)],"tn")
    p=won("zzcab"); print("opens in",G(PR+"._camView"))
    I2=["get camera Transform.position","get camera Transform.eulerAngles","get %s.T"%CK]
    num=lambda s:[float(x) for x in s.strip("()").split(",")]
    for i in range(4):
        v=G(PR+"._camView"); S("v%d"%i,w=960,wait=.3); print(i,v)
        if v=="ThirdPerson":
            o=[]
            for _ in range(8): t=R(I2); o.append((re.findall(r"T = ([\d.]+)",t),[tuple(round(a,1) for a in num(x)) for x in re.findall(r"= (\([^)]*\))",t)])); time.sleep(.4)
            print("\n".join(map(str,o)))
        key("2F"); 
    print("wrapped to",G(PR+"._camView")); print("\n".join(x[:200] for x in log(p,"view|Held|xception|rror")))
