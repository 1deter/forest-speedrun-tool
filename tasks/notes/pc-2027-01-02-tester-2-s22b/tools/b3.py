# T-1258 once more: the spot is the shore itself; the run begins when geese are on the water near
def nearg(): return [v for v in gees()[2] if v[0]<36 and v[1][1]<60]
def armg(r,out):
    z=time.time()
    while time.time()-z<75 and len(nearg())<2: g.run("wait 1")
    out["armed"]=(round(time.time()-z),[(round(v[0]),[round(c) for c in v[1]]) for v in nearg()])
def aimg(r,out):
    for n in range(3):
        at,eye,o=gees(); near=nearg(); out.setdefault("geese",[]).append([(round(v[0]),round(v[1][1])) for v in o][:6])
        t=(near or o)[0]; yaw=math.degrees(math.atan2(t[1][0]-eye[0],t[1][2]-eye[2]))%360; pitch=-math.degrees(math.asin((t[1][1]-eye[1])/t[0]))
        g.run("tp %.2f %.2f %.2f %d"%(at[0],at[1]+.05,at[2],round(yaw)),*S.tilt(round(pitch)),"wait 0.3"); S.moment(r,out,"goose-%d"%(n+1)); g.run("wait 1.5")
SID="e2e-s22-shore%d"%GN; GN+=1
og=S.film(r,SID,[(0.5,aimg,None),(0,("wait 0.5",),"end")],state={"hands":True},at=(642,61.2,402.7),armed=armg); show(og.get("armed"),og["geese"],{k:round(v["t"],1) for k,v in og["at"].items()})
mk=S.show(r,SID); S.view(r,"FirstPerson")
for n in ("goose-1","goose-2","goose-3"):
    g.run(*S.stand(r,og["at"][n]["t"])); r.shot("rep-"+n); show(n,m39.copies(r))
x.leave(r); show(errs(mk)); pr=[]; bx=(int(W_*.35),int(H_*.38),int(W_*.65),int(H_*.62))
for n in ("1","2","3"):
    for k in ("run-","rep-"): small(k+"goose-"+n,"g"+k+n,bx,700); Image.open("C:/ForestCopies/s22-g%s%s.jpg"%(k,n)).save(r.folder/("g"+k+n+".jpg")); pr.append("g"+k+n)
sheet("geese",pr,2); Image.open(r.folder/"geese.jpg").save("C:/ForestCopies/s22-geese.jpg")
