from wt import *
k=1.92; ns=[]
def sh(n,c=(0,0,1250,1080)): S(n,crop=c,w=620,wait=.1); ns.append(n)
click(219*k,141*k); sh("kv0"); click(272*k,141*k); sh("kv0t"); click(305*k,141*k); sh("kv0f"); click(160*k,141*k); 
R(["tab settings","wait .3"]); click(130*k,99*k); click(222*k,165*k); sh("kv1"); typ("crou"); sh("kv2"); key(ENT); time.sleep(.6); sh("kv3"); key(SC["k"]); time.sleep(.4); sh("kv4")
click(222*k,188*k); time.sleep(.2); typ("run"); sh("kv5"); key(ENT,.4); time.sleep(.6); sh("kv6"); key(ENT); time.sleep(.5); sh("kv7")
subprocess.run([sys.executable,"sh.py","kv_all","4","480"]+ns)
