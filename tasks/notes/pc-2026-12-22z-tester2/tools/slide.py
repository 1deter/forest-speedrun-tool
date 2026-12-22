"""slide.py <rec> <play> T0=live ...: moving while the live one stands, steps, yaw lag, big errors with their times"""
import sys,io,contextlib,math
with contextlib.redirect_stdout(io.StringIO()): import cmp
for k,r in (x.split("=") for x in sys.argv[3:]):
    v=cmp.P[k]; R=cmp.R[r]; sl=[];big=[];tot=0;js=[]
    W=0.25; t=v[0][0]+W
    while t<v[-1][0]-W:
        a,b=cmp.at(v,t),cmp.at(v,t+W); c,d=cmp.at(R,t),cmp.at(R,t+W)
        if a and b and c and d:
            tot+=1; sp=math.dist(a[0][:3],b[0][:3])/W; lv=math.dist(c[0][:3],d[0][:3])/W
            if sp>0.3 and lv<0.1: sl.append((round(t,2),round(sp,2)))
            e=math.dist(a[0][:3],c[0][:3])
            if e>0.25: big.append((round(t,2),round(100*e)))
        t+=0.05
    st=lambda V:[(round(y[0],2),round(math.dist(x[2][:3],y[2][:3]),2)) for x,y in zip(V,V[1:]) if math.dist(x[2][:3],y[2][:3])>.36]
    Y=[]
    for ms in range(-100,101,10):
        E=[abs((q[0][3]-s[2][3]+180)%360-180) for s in v[::3] for q in [cmp.at(R,s[0]+ms/1000)] if q]; Y.append((sum(E)/len(E),ms))
    print(k,"| slides %d of %d"%(len(sl),tot),sl[:6],"| over 25 cm %d"%len(big),big[:8],"| steps over 36 cm live",st(R)[:6],"copy",st(v)[:6],"| yaw best offset ms",min(Y))
