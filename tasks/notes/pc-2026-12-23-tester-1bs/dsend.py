from g import *
p=os.path.getsize(q.LOG); clip("https://www.youtube.com/watch?v=aaaaaaaaaaa"); front()
key("42",.1); time.sleep(1); grab("e1",700); hot("1D","2F"); time.sleep(.6); grab("e2",700); key("1C",.05); t0=time.time(); time.sleep(1); grab("e3",700)
key("3C",.05); time.sleep(1.2); grab("e4",700); print("F2 at %.1f"%(time.time()-t0)); key("42",.1); time.sleep(1.2); grab("e5",700); print("F8 at %.1f"%(time.time()-t0))
while time.time()-t0<40 and not log(p,"not sent - "): time.sleep(.3)
print("answer at %.1f"%(time.time()-t0)); time.sleep(.6); grab("e6",700); print("\n".join(log(p,"SrcSend")))
from PIL import Image
s=Image.new("RGB",(1400,1182))
for i in range(6): s.paste(Image.open("../shots/e%d.jpg"%(i+1)),(i%2*700,i//2*394))
s.save("../shots/e_all.jpg")
