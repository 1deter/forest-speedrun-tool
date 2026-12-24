from z import *; from PIL import Image
ts=[4.0,5.312,6.8,7.552,8.3]; n=[]
for i,a in enumerate(ts): seek(a); R("set %s %s.Paused true"%(P,C),"set %s %s.T %.4f"%(P,C,a),"wait .4","shot k%d"%i); n.append("k%d"%i)
shot(*n); w=Image.new("RGB",(1700,190))
for i,k in enumerate(n): w.paste(Image.open(O+"/%s.png"%k).convert("RGB").crop((780,720,1120,910)),(i*340,0))
w.save(O+"/keys.png"); m=mark(); esc(); time.sleep(3); print("cam",on(),pos()); since(m,"xception|put back|not all")
