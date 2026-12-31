# step 10: START GAME, both skip once both sit in the plane, the teammate watched to 6 s after control; then the host moves
from watch import *
tag=sys.argv[1]; a=marks(tag); C.begin(h,print)
print(watch(tag,a[1],110,6,[(lambda k,v,c: v=="PlaneCrash" and k>16 and planes(), lambda:[s.run("press Jump 3") for s in (h,j)])]))
print("host",logwait(h,a[0],r"Run mode: attempt \d+ started[^\n]{0,60}",20))
real(h,"key",0.2,"11",0.3); time.sleep(3); pic(tag+"-run"); print("host's timer line:"); say(h,a[0],"Co-op run|Run mode: attempt",8); say(j,a[1],"Co-op run|Run mode: attempt|xception",8)
