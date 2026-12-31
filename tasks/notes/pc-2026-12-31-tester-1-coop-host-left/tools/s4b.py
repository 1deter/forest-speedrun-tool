from s3 import *
a=mark("s4"); t=time.time()
if not re.search("teammate's control",j.log_since(a[1])): j.do("press Jump 3")
print("teammate",logwait(j,a[1],r"Co-op run: a teammate's control[^\n]*",30)); print(logwait(j,a[1],r"Co-op run: (the host left|the lobby's data)[^\n]*",8),"%.1f s after the skip"%(time.time()-t))
pic("s4-notice",(j,)); say(j,a[1],"Co-op run|Run mode: attempt",12)
