# where the door's lock shows: the other side, near, and a push
DX,DZ=636.0,-711.0
for n,(dz,yaw) in {"in2":(2,180),"in1.3":(1.3,180),"out1.3":(-1.3,0)}.items():
    g.run(BB.probe("Stand",DX,DZ+dz,yaw),"wait 1"); r.shot("lk-"+n)
    show(n,[l[:110] for l in g.run("type WallDoor 6 max=4",errors_ok=True)[0].lines])
