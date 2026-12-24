from door506 import *
TM="get static:UnityEngine.Time time"; R(["select zz506door"]); todoor(); a=files(); p=os.path.getsize(q.LOG)
t=R([TM,"press Take","wait 5.38","capture zz506i",TM],60); T=[float(x) for x in re.findall(r"time = ([\d.]+)",t)]; print("asked at",round(T[1]-T[0],2),re.findall(r"error[^\n]*",t),"let go",letgo(p),"let-go after",round(float(G("static:UnityEngine.Time time").split()[0])-T[0],2),diff(a,files()))
from PIL import Image
D_=q.DIR; o=Image.new('RGB',(1400,455))
for i,n in enumerate(['e0','e1']): o.paste(Image.open(D_+'/'+n+'.png').convert('RGB').resize((700,455)),(i*700,0))
o.save('../shots/esheet.jpg')
