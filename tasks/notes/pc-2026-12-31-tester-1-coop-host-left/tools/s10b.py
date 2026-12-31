from lib import *
a=marks("s10b"); C.begin(h,print); seen=None
C.until("the host's world",60,lambda:C.world(h)); C.until("the second world",90,lambda:C.world(j)); skip()
print("host",logwait(h,a[0],r"Run mode: attempt \d+ started[^\n]*",50))
C.until("the teammate can move",40,lambda:j.get(LP,"Inventory.CurrentView")=="World"); pic("s10-control")
real(h,"key",0.2,"11",0.3); time.sleep(4); pic("s10-run"); st()
for x,m in ((h,a[0]),(j,a[1])): say(x,m,"Co-op run|Run mode|Notice",12)
