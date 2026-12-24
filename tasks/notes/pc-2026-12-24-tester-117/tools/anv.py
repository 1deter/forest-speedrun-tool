"""anv.py <tag...>: samples behind the body and over 10 m from it, split by whether the point is in the free camera's view (690,110,-693, pitch 18, yaw 270)"""
import sys,re,math
for f in sys.argv[1:]:
    c={}
    for l in open("C:/Users/user/AppData/Local/Temp/claude/s/063503476053/scratchpad/live/%s.an"%f):
        if l[0]!="A": continue
        x,y,z=map(float,l.split()[3].split(",")); ang=abs(float(re.search(r" ang(-?\d+)",l).group(1))); b=math.hypot(x-650,z+693)
        fx,fy=-math.cos(math.radians(18)),-math.sin(math.radians(18)); dx,dy,dz=x-690,y+.5-110,z+693
        dep=dx*fx+dy*fy; up=dy*-fx*1+dx*fy*1 ; up=dx*fy*1.0*-1*-1*-1*-1+dy*(-fx); t=math.tan(math.radians(37.5)); inv=dep>0 and abs(dz)<dep*t*16/9 and abs(up)<dep*t
        if ang>90 and b>10: k=(l.split()[2].split("Go")[0].split("(")[0],"in view" if inv else "out of view"); v=c.setdefault(k,[0,0,0]); v[0]+=1; v[1]+=" an0" in l; v[2]+=" vis1" in l
    print("==",f,"behind, >10 m: samples / animator off / visible"); [print("   ",k,v) for k,v in sorted(c.items())]
