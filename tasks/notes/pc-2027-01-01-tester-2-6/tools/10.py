# the door with the bar (630, -690): its Lock, and where the picture shows
b_=g.run("find WallDoorBuilt",errors_ok=True)[0].lines; h=re.search(r"#-?\d+",b_[0]).group(0); t=g.run("inspect %s"%h)[0].lines
k=[re.search(r"#-?\d+",l).group(0) for l in t if " Lock " in l][0]; q=g.run("inspect %s"%k)[0].lines; show([l[:130] for l in q][2:30])
p=[float(v) for v in re.search(r"position \(([^)]*)\)"," ".join(q)).group(1).split(",")]
for n,(dx,yaw) in {"e2":(2,270),"e1.2":(1.2,270),"w2":(-2,90),"w1.2":(-1.2,90)}.items():
    g.run("tp %.2f %.2f %.2f %d"%(p[0]+dx,p[1]+0.5,p[2],yaw),"wait 1.2"); r.shot("lo-"+n)
show([l[:130] for l in g.run("fields %s WallDoor"%k,errors_ok=True)[0].lines][:24])
