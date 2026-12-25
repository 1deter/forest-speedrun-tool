from c3 import *
from mkr import rec,SG
foes(); p=g.pos(); mkspot('e2e-g-cv',start='event first-input')
e2e.segments(ctx(),f.spot('e2e-g-cvl',*p,start='event first-input',more='restore  = load')); shutil.copyfile(SG/'e2e-g-cv.fosave',SG/'e2e-g-cvl.fosave'); rr('wait 1')
rec('e2e-g-cvl',0.8)
