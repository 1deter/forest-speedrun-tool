# step 3: the teammate leaves first
from leave import *
a=marks("s3"); leave(); time.sleep(12); pic("s3",(h,j))
for x,m in ((h,a[0]),(j,a[1])): print(x.name,"host-left / lobby-gone lines:",re.findall(r"Co-op run: (?:the host left|the lobby's data)[^\n]*",x.log_since(m)))
say(h,a[0]); say(j,a[1])
