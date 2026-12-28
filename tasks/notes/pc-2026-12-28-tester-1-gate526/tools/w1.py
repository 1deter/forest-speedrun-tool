exec(open("C:/ForestCopies/t96/rr.py").read())
N=sys.argv[1]; out=json.load(open("C:/ForestCopies/t96/r/%s-out.json"%N)); names=["f1","f2","f3"]
m0=mark(); t0=time.time(); S.show(r,N); print("WATCH up %.1f s"%(time.time()-t0))
S.beside(r,out,names,"pairs"); 
for n,way in out["ways"].items():
    off=[]
    for t,at in way:
        run(*S.stand(r,t)); near=[e2e.dist((p[0],0,p[2]),(at[0],0,at[2])) for _,p in F35.bodies(r,live=False)]
        off.append(round(min(near),2) if near else None)
    print(n,"copy from live one, m:",off,"moved",round(e2e.dist(way[0][1],way[-1][1]),1))
for l in said(m0,"Replay actors","xception","[Error","[Warning"): print("LOG",l[:260])
ims=[]
for n in names: ims+=[Image.open(FO/("run-%s.png"%n)).convert("RGB").resize((800,450)),Image.open(FO/("replay-%s.png"%n)).convert("RGB").resize((800,450))]
s=Image.new("RGB",(1600,1350)); [s.paste(m,(i%2*800,i//2*450)) for i,m in enumerate(ims)]; s.save("C:/ForestCopies/t96/out/pairs-%s.jpg"%N,quality=85)
