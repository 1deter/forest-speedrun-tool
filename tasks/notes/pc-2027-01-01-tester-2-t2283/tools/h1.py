# the same, at more places
import math
for X,Y,Z in ((428,80,-4),(385,78,285),(652,110,-560),(560,110,-700),(740,110,-690)):
    g.run("tp %g %g %g 0"%(X,Y,Z),"wait 2.5"); P_=S.nearest(r,"FireDamage",110)+S.nearest(r,"FireDamageTree",110)
    pr=sorted((round(math.dist(F_[0:3:2],G_[0:3:2]),1),F_,G_) for i,(h,F_) in enumerate(P_) for k,G_ in P_[i+1:] if 0.3<math.dist(F_[0:3:2],G_[0:3:2])<3)
    show((X,Z),len(P_),"pairs",len(pr),pr[:3])
