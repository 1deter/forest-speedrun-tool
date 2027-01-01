W="get %s FpCharacter.Grounded"%L
for i in range(2):
    beside(); g.run("wait 1"); a=feet(); m=r.mark(); g.run("restore t545b-away","wait 3",timeout=120); b_=feet(); g.run("wait 4"); c=feet(); g.run("axis Vertical 1 0.4","wait 1.2","release all"); show("load from the camp",i+1,"| there",a[0],a[2],"| 3 s",b_[0],b_[2],"| 7 s",c[0],c[2],"| after a step",feet()[0],feet()[2],short(m))
beside(); g.run("wait 1"); a=feet(); g.run("tp 620 95.05 -693 270","wait 3"); show("only put there, no load | there",a[2],"| 3 s",feet())
