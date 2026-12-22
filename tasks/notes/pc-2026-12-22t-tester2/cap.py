"""cap.py <spot>: goes to the spot and saves its start state"""
import sys,re,b
s=sys.argv[1]; M="BepInEx_Manager OverlayPlugin._host._modules[practice]"
b.run("go %s\nwait 3"%s,60)
n=sys.argv[2]
b.show(b.run("call static:RD%sRep Cap\nwait 4\nwaitidle 30\nspots t17"%n,60))
