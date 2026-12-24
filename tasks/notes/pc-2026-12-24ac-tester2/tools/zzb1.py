import sys; W=sys.argv[1:]; sys.argv=["x"]
import ob; from ob import *
M="OverlayPlugin._host._modules[practicerun]"; C=M+"._clock"; F="call static:Fp4 "; OUT=Path(D+"out"); R_=R
def q(l): return said(R(F+l)[0])
def on_(): return G.get(P,M+"._camOn")=="True"
def to(T,p): return ["set %s %s._camSnap true"%(P,M),"set %s %s.T %.3f"%(P,C,T),"set %s %s.Paused %s"%(P,C,p)]
def watch(): R("call %s %s.ToggleReplayCamera"%(P,M),"wait 3")
def rows(out,n,w=640):
    from PIL import Image; h=w*9//16; c=max(map(len,n)); S=Image.new("RGB",(c*w,h*len(n)))
    for j,r in enumerate(n):
        for i,k in enumerate(r): S.paste(Image.open(OUT/(k+".png")).convert("RGB").resize((w,h)),(i*w,j*h))
    S.save(OUT/out,quality=80)
"""zzb1.py pace <index> [t0 t1] | pause <t>... | world <tag> : T-2153 3's rest, run e2e-bush3"""
B={"B1":"658.1,-697.7","B2":"667.7,-691.5"}; TX=OUT.as_posix()+"/zb.txt"
def parse():
    o=[];cur=None
    for l in open(TX):
        if l[0]=="@": cur={"T":float(l.split()[1])}; o.append(cur); continue
        p=l.strip().split("|")
        for k,v in B.items():
            if p[0]==v: cur[k]=(p[1][0]+p[2][0],round(float(p[3])*float(p[4]),2),p[5])
    return o
def tell(o):
    for k in B:
        last=None
        for r in o:
            if k in r and r[k][0]!=last: print("  ",k,"T %.2f"%r["T"],r[k]); last=r[k][0]
        for a,b in ((9,12),(15,18)):
            v=[r[k][1] for r in o if k in r and a<r["T"]<b]; v and print("  ",k,"bend at T %d-%d: %.2f to %.2f"%(a,b,min(v),max(v)))
if not on_():
    R_("set static:Cheats NoEnemies true","set static:Cheats GodMode true","tab close","call %s OverlayPlugin._host._modules[practice].Reload"%P,"select e2e-bush3","tp 640 95.1 -660 0","wait 1"); ob.dlls(); watch()
print("on",on_(),"of",G.get(P,C+".Duration"))
assert "31.98" in str(G.get(P,C+".Duration"))
if W[0]=="pace":
    i=int(W[1]); t0,t1=map(float,W[2:4]) if len(W)>3 else (3.5,18.0); v={2:.5,3:1,4:2}[i]
    R_("set %s %s.SpeedIndex 3"%(P,C),*to(t0,"true"),"wait .6",F+"BRec %s 0.05"%TX,"set %s %s.SpeedIndex %d"%(P,C,i),"set %s %s.Paused false"%(P,C)); a=time.time(); n=[]
    for m in (5.2,16.5):
        while float(q("Clock").split()[-1])<m and m<t1: time.sleep(.03)
        if m<t1: R_("shot zb%d_%d"%(i,m)); n.append("zb%d_%d"%(i,m))
    while float(q("Clock").split()[-1])<t1: time.sleep(.05)
    print("real seconds for %.1f s of the run: %.1f"%(t1-t0,time.time()-a)); R_(F+"Stop","set %s %s.Paused true"%(P,C),"set %s %s.SpeedIndex 3"%(P,C)); tell(parse()); n and (shots(OUT,n),rows("zb%d.jpg"%i,[n],w=640))
if W[0]=="pause":
    n=[]
    for T_ in map(float,W[1:]):
        R_(*to(3.5,"false")); 
        while float(q("Clock").split()[-1])<T_-.05: pass
        R_("set %s %s.Paused true"%(P,C),F+"BRec %s 0.05"%TX,"shot zp%d_a"%(T_*10),"wait 4","shot zp%d_b"%(T_*10),"set %s %s.Paused false"%(P,C),"wait 1.2",F+"Stop","set %s %s.Paused true"%(P,C)); o=parse(); print("paused at",o[0]["T"])
        for k in B: 
            h=[r for r in o if r["T"]==o[0]["T"]]; g=[r for r in o if r["T"]>o[0]["T"]]; print("  ",k,"while paused:",[h[int(x*(len(h)-1))][k][:2] for x in (0,.1,.25,.5,.75,1)],"then played:",[(r["T"],)+r[k][:2] for r in g[::4]][:8])
        n.append(["zp%d_a"%(T_*10),"zp%d_b"%(T_*10)]); shots(OUT,n[-1])
    rows("zp.jpg",n,w=640)
