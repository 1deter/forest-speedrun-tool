# T-2603 step 4 (try 2) with pictures of the two from 4 m: g86c.py <own> <esc> <wait>, CAMP=1
from g8 import *
import math
TILT=['set %s CamRotator.targetAngles -15,0,0'%ME,'set %s CamRotator.followAngles -15,0,0'%ME,'set %s CamRotator.fixCameraRotation true'%ME]
own,d,w=sys.argv[1],sys.argv[2],float(sys.argv[3]); S=startset('e2e-g-cvl'); foes()
if os.environ.get('CAMP'): rs('e2e-g-camp',1.5); foes(); move(.2)
rs(own,1.5); foes(); move(.2); time.sleep(w)
L=Log2(); b=look('before',start=S); P=list(b.values()); T=esc_watch('e2e-g-cvl',d,L); at=At(T); at(3); c=look('+3',None,P,S); move(.2)
rr('tp -560.3 -5.2 838.9 257',*TILT,errors_ok=True); names=[]
for t in (6,9,13,18,28):
    at(t); n='g86c-%d'%t; shot(n); im=Image.open('shots/%s.jpg'%n) if 0 else __import__('PIL.Image',fromlist=['x']).open('shots/%s.jpg'%n); im.point([min(255,int(255*(i/255)**.45)) for i in range(256)]*3).save('shots/%s.jpg'%n); names.append(n)
    print('t',round(time.time()-T,1)); look('+%d'%t,c,P,S) if t in(6,9,18,28) else 0
logs_(L); sheet('g86c',*names,w=640)
