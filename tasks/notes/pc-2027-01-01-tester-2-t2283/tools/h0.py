# pairs of plants that can burn, within 3 m of each other
import math
y=x.calm(r); g.run("tp %.2f %.2f %.2f 300"%(F.X+2,y+0.2,F.Z-2),"wait 2"); P_=S.nearest(r,"FireDamage",110)
pr=sorted((round(math.dist(F_[0:3:2],(F.X,F.Z))),round(math.dist(F_[0:3:2],G_[0:3:2]),1),F_,G_) for i,(h,F_) in enumerate(P_) for k,G_ in P_[i+1:] if math.dist(F_[0:3:2],G_[0:3:2])<3)
show(len(P_),"pairs",len(pr),*["\n  %s"%(p,) for p in pr[:7]])
