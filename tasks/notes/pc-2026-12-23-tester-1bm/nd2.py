from rn1 import *
from lt import fin
import json,subprocess
k0=T; A={}
R(["tp 620.55 95.3 -715.5 0","wait .6"]); SS("g0"); R(["tp 620.55 95.3 -712.4 0","wait .3"]); move(5,0,60); time.sleep(.4); SS("g1"); move(4,15,0); SS("g2",.05); move(4,-15,0)
key(SC["e"]); time.sleep(.6); SS("g3"); json.dump(T,open("nd.json","w")); fin("zzb1"); print(T)
