# T-2602 step 2. g2.py cv: plain RESTART of the cave spot three times; g2.py cn: that place captured anew, then twice more
from g8 import *
def one(sid,n,pic=None):
    foes(); rs(sid,.5); foes(); move(.2); at=At(time.time()); at(3); c=look('%s #%d +3'%(sid[6:],n)); at(10); return look('#%d +10'%n,c,None,None,pic)
L=Log2()
if sys.argv[1]=='cv':
    for k in range(3): one('e2e-g-cv',k,'g2-cv%d'%k)
    sheet('g2','g2-cv0','g2-cv1','g2-cv2',w=640)
else:
    print('capture now'); mkspot('e2e-g-cn'); look('captured')
    for k in range(2): one('e2e-g-cn',k,'g2-cn%d'%k)
    sheet('g2n','g2-cn0','g2-cn1',w=640)
logs_(L)
