# control: the cave without a replay, then out
import sys; sys.argv=['c4','x','x','0']
from c3 import *
src=open('c4.py').read(); exec(src[src.index('def places'):src.index('def lights')])
foes(); rs('e2e-g-cv',4.5); rr('axis Vertical 1 0.1','wait 0.2','release all',errors_ok=True); time.sleep(4); places('in cave')
rr('tp 428 79 -4 270','wait 0.3',errors_ok=True); places('out'); time.sleep(5); places('out+5'); time.sleep(5); places('out+10'); shot('out-control')
