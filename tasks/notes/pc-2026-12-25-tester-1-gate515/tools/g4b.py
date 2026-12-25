from q import *
from PIL import Image
rs('e2e-g-sl',4); shot('g4-quick',1920); 
for q in ('fields player/ControllerObjects/SpecialItems LighterControler',): b=rr(q,errors_ok=True)[0]; print((b.error or '\n'.join(b.lines))[:900])
a=Image.open('shots/g4-quick.jpg'); print(a.size)
rs('e2e-g-ax3',2); full('e2e-g-sl'); shot('g4-full2',1920); rr('wait 5'); shot('g4-full3',1920)
o=Image.new('RGB',(1200,500))
for i,n in enumerate(('g4-quick','g4-full2','g4-full3')): o.paste(Image.open('shots/%s.jpg'%n).crop((480,560,880,1060)),(i*400,0))
o.save('shots/B.jpg')
