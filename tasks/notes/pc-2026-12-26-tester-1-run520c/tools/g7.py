# T-2603 steps 1 + 7: RESTART <spot>, step up to the two lifted ones, pictures in the first 20 s and at +28
import sys
from g8 import *
sys.path.insert(0,'C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/vibrant-galileo-333bbf/tests/rounds')
from PIL import Image,ImageEnhance
import math
TILT=['set %s CamRotator.targetAngles -15,0,0'%ME,'set %s CamRotator.followAngles -15,0,0'%ME,'set %s CamRotator.fixCameraRotation true'%ME]
sid,tag=sys.argv[1],sys.argv[2]; S=startset('e2e-g-cvl'); L=Log2(); foes(); rs(sid,1); foes(); move(.2); at=At(time.time())
at(2.5); look('+2.5',None,None,S)
A=(-564.8,-7.2,837.9); P=(-560.3,-5.2,838.9)
yaw=math.degrees(math.atan2(A[0]-P[0],A[2]-P[2]))%360
rr('tp %.2f %.2f %.2f %.0f'%(P+(yaw,)),*TILT,errors_ok=True)
names=[]
for t in (4,5,6,7,9,13,18,28):
    at(t); n='%s-%d'%(tag,t); shot(n); im=Image.open('shots/%s.jpg'%n); im=im.point([min(255,int(255*(i/255)**.45)) for i in range(256)]*3); im.save('shots/%s.jpg'%n,quality=85); names.append(n)
    print('t',round(time.time()-at.T,1),e2e.fmt(g.pos()))
    if t in(9,18,28): look('+%d'%t,None,None,S)
logs_(L); sheet(tag,*names,w=640)
