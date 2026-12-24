from dg import *
PD=M+"._timer._panelDrawn"
def rects(): return nums(G(PD)),nums(G(IN+"_blockRect"))
def held(x0,y0,x1,y1,l):
    front(); I.point_at(int(x0),int(y0)); time.sleep(.12); I.mouse(0,0,0,2); time.sleep(.08)
    for i in range(1,13): I.point_at(int(x0+(x1-x0)*i/12),int(y0+(y1-y0)*i/12)); time.sleep(.015)
    time.sleep(.15); a=rects(); I.mouse(0,0,0,4); time.sleep(.3); b=rects(); print("%-14s held %s | after %s %s"%(l,a,b,"SAME" if all(abs(p-q_)<1.01 for u,v in zip(a,b) for p,q_ in zip(u,v)) else "MOVED"))
if __name__=="__main__":
    RES(1440,1080); print(rects()); p,b=rects()
    held(p[0]+100,p[1]+200,p[0]-60,p[1]+260,"panel move"); p,b=rects()
    held(p[0]+1,p[1]+150,p[0]+61,p[1]+150,"panel left"); p,b=rects()
    held(p[0]+p[2]-1,p[1]+150,p[0]+p[2]+79,p[1]+150,"panel right"); p,b=rects()
    held(p[0]+150,p[1]+p[3]-1,p[0]+150,p[1]+p[3]+70,"panel bottom"); p,b=rects()
    held(b[0]+142,b[1]+25,b[0]-300,b[1]-60,"inputs move"); p,b=rects()
    held(b[0],b[1]+90,b[0]-50,b[1]+90,"inputs left"); p,b=rects()
    held(b[0]+b[2],b[1]+90,b[0]+b[2]+50,b[1]+90,"inputs right"); p,b=rects()
    held(b[0]+80,b[1]+b[3],b[0]+80,b[1]+b[3]+40,"inputs bottom")
    print(rects(),cv()); S("g0",None,1300)
