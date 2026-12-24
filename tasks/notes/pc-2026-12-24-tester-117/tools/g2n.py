from g2 import *
def near(kind,tag,d=3.5,h=1.6,pitch=20):
    """camera beside the nearest live animal of that kind where it is, looking at it with the sun's shadow in view"""
    t=R(["call static:An6 List 25"]); c=[(float(m[4]),m) for m in re.findall(r"(%s\S*) (#-?\d+) (-?[\d.]+,-?[\d.]+,-?[\d.]+)()? d(\d+)"%kind,t)]
    if not c: print(tag,kind,"none"); return False
    m=min(c)[1]; x,y,z=map(float,m[2].split(",")); R(["call %s._replayCam.Place %.2f,%.2f,%.2f %s 180"%(PM,x,y+h,z+d,pitch),"wait .25"]); S(tag,w=900,wait=.1)
    print(tag,m[0],m[2]); return True
