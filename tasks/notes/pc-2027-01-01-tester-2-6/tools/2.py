# T-1282, T-1185: one long run: a prompt held, two timed bombs, the bag
SID="e2e-6-long"; BX,BZ=636.0,-705.0; at0=U.hearth(r)
def fire(r,out): g.run(*S.go_to(at0,pitch=50),"wait 1.2")
def bomb(name,x,pitch):
    def go(r,out):
        y=S.lib(r).here(r)[1]; g.run("tp %.1f %.2f %.1f 270"%(x,y+0.3,BZ),*S.tilt(pitch),S.add(S.BOMB,1),S.equip(S.BOMB),"wait 2","press Fire1 6")
        out.setdefault("thrown",{})[name]=S.number(g.run(S.elapsed(r))[0]); tr(out,name,8)
    return go
out=S.film(r,SID,[(1.5,fire,"prompt"),(4,("hold Take 0.2","wait 0.1"),"let-go"),(7,None,"waits"),(9.5,("hold Take 1.5","wait 0.25"),"held"),(12,None,"lit"),
  (13,bomb("near",BX,55),"after1"),(26,bomb("far",BX+6,0),"after2"),(38,R28.bag_open,"bag"),(41,None,"bag-late"),(43.5,R28.bag_shut,"shut")],state={"hands":True})
show("thrown",out.get("thrown"),"moments",{k:round(v["t"],2) for k,v in out["at"].items()})
for n in ("near","far"): q=shakes(out["tr"][n]); show(n,len(out["tr"][n]),"readings; jumps",q[:14],len(q))
show("file",[str(q)[-60:] for q in S.lib(r).files(r).runs(SID)]); show("said",[l[-170:] for l in out["said"]][:12])
