"""z2.py <spot> <tag>: step 2: Snap at the start, WATCH to the end, ESC, Snap at 1 and 15 s"""
from zl import *
i,n=sys.argv[1:3]
R(["select "+i,"go "+i,"wait 5"]); snap(n+"_0"); m=mark(); watch(); d=float(G(M+"._clock.Duration")); play(); time.sleep(d+1); print("T",G(M+"._clock.T")); snap(n+"_r"); esc(); time.sleep(1); snap(n+"_1"); time.sleep(14); snap(n+"_2")
fe(n+"_0",n+"_r"); diff(n+"_0",n+"_r"); diff(n+"_0",n+"_1"); diff(n+"_0",n+"_2"); since(m); print(P())
