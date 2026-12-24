from r2b import *
R_("restart e2e-seam","wait 2","set static:Cheats NoEnemies true",timeout=60); amount(29,4); amount(83,50); R_(*[put_(29,k,"StickyProjectile") for k in range(4)],*[put_(83,k,"ModernAmmo") for k in range(50)]); R_("capture e2e-bonus-src","wait 1",timeout=60); setup(); show("start state")
