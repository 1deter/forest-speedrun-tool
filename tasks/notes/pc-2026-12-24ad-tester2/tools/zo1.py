from rk2 import *
import statistics
g0=gy(650,Z); f=lambda x:gy(x,Z); Y=f(650); print("ground",[round(f(x),2) for x in (650,645,640,635,630,625,620,615)])
# r5z: start on the first input; ONE walked into at x 640, TWO only by a jump over 634, THREE 0.25 m beside the path at 626..624, end 612
head=2.6
spot("r5z","650 %.2f -693 270 0"%(Y+2.45),"event first-input","box 612 %.2f -693 1 20 20"%Y,
 "check    = box 640 %.2f -693 2 6 6\nsplit    = Walk\ncheck    = box 632 %.2f -693 4 0.6 6\nsplit    = Jump\ncheck    = box 624 %.2f -691.5 2 6 1.2\nsplit    = Shoulder"%(f(640)+2,f(632)+5.7,f(624)+2))
if A0[-1]!="x2": R("select r5z","restart r5z","waitidle 10","wait .5","shot z0"); shot("z0")
CK="get %s %s._timer.Status"%(P,M); DT="get static:UnityEngine.Time unscaledDeltaTime"
def pr(bs):
    o=[]
    for b in bs:
        if b.cmd==DT: d=float(str(e2e.parse_value(b.lines[0])).split()[0])
        elif b.cmd==CK: s=b.lines[0].split('= ')[-1][1:24]
        elif b.cmd=="player": v=re.search(r"\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)",b.lines[0]); o.append((d,s)+tuple(float(q) for q in v.groups()))
    return o
def walk(jump):
    m=mark(); R("release all","restart r5z","waitidle 10","wait .3"); S=[DT,CK,"player"]
    s=pr(R("axis Vertical 1 9","wait 1.9",*S*25,*(["press Jump 3"] if jump else []),*S*70,timeout=60)); s+=pr(R(*S*100)); s+=pr(R(*S*100)); s+=pr(R(*S*60)); last=None
    for q in s:
        w=q[1].split("  ")[0]
        if w!=last: last=w; print("  ",q)
    d=[q[0]*1000 for q in s]; print(" frames ms: median %.1f p99 %.1f max %.1f; x %.1f -> %.1f; top y %.2f"%(statistics.median(d),sorted(d)[int(len(d)*.99)-1],max(d),s[0][2],s[-1][2],max(q[3] for q in s))); since(m,"checkpoint|finished|xception")
walk(False); walk(True); R("release all")
