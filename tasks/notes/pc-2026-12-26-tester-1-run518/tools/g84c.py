# control: the cave without a replay for <s>, then out by tp. g84c.py <own> <s> <n>
from g8 import *
own,w,n=sys.argv[1],float(sys.argv[2]),int(sys.argv[3])
for k in range(n):
    foes(); rs(own,2.5); foes(); move(.2); L=Log2(); time.sleep(max(0,w-3)); look('in'); rr('tp 428 79 -4 270','wait 0.3',errors_ok=True); at=At(time.time()); at(2); look('out +2'); at(10); look('out +10')
    logs_(L)
