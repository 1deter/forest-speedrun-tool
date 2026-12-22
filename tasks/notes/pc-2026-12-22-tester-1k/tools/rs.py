from h import *
import subprocess
w=sys.argv[1]; n=[]
def s(l): S("z%s-%s"%(w,l),w=960,wait=.6); n.append("z%s-%s"%(w,l))
R(["restart s-3a58ac22f1ef","wait 3"]); s("timer")
key("3C"); time.sleep(.6)
for t in("practice","views","settings"): R(["tab "+t]); s(t)
subprocess.run([sys.executable,"sh.py","z%s_all"%w,"2","960"]+n)
