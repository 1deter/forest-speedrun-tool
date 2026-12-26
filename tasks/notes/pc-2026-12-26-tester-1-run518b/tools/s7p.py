# step 7, second half: plain cave RESTART, Quick then Quick: times and log
from g8 import *
foes(); rs('e2e-g-cv',1); L=Log2()
for k in range(2):
    spikes(); t=time.time(); rs('e2e-g-cv',1.5); print('restart',k,'%.2f s; frames'%(time.time()-t-1.5),' '.join(spikes())[:260]); look('after')
logs_(L)
