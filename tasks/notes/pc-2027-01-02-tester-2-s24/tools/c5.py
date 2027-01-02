h=seat(); g.run("wait 1"); w0=(rafts(),me(),ride()); show("before WATCH",w0); mk=S.show(r,"t1214-raft2"); ns=["on","oar","rowing","rowed"]
S.beside(r,o3,ns,"one raft under him",sight="FirstPerson",tag="r1",crop=None); S.view(r,"ThirdPerson"); g.run(*S.stand(r,o3["at"]["rowing"]["t"])); g.run("wait 1"); r.shot("r3"); show("in the replay: live rafts",rafts(),"me",me()); 
x.leave(r); g.run("wait 2"); w1=(rafts(),me(),ride()); show("after ESC",w1,errs(mk)); r.shot("r4"); row(h,4); g.run("wait 1"); show("rowed again",rafts(),ride()); g.run("press Take 3","wait 1")
sheet("q1",["run-"+n for n in ns]+["r1-"+n for n in ns]+["r3","r4"],4,".png"); i=Image.open(r.folder/"q1.jpg"); i.thumbnail((1900,1100)); i.save(r.folder/"q.jpg",quality=85)
