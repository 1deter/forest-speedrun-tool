"""n7.py <spot> <tag> <frames..>: stand at 750, WATCH a spot whose start is 500 m off, ESC, one picture N frames later (a bridge line = a frame); each N its own round"""
import sys; I,TAG,N=sys.argv[1],sys.argv[2],[int(v) for v in sys.argv[3:]]
from z import *
n=[]; K="on"
for k in N:
    R("go "+I,"wait .5","tp 750 %.1f -693 270"%(gy(750,-693)+2.4),"wait 4","select "+I,"tab close"); cmpbest("Last"); watch()
    if not on(): sys.exit("no camera")
    time.sleep(2); nm="%s_%d"%(TAG,k); a=mark()
    r=esc(*(["get static:UnityEngine.Time frameCount"]*(k+1)),"shot "+nm); print(k,"frames",[b.lines[0].split("=")[1].strip() for b in r[1:-1]][:1],r[-1].lines[0][-14:] if r[-1].lines else r[-1].error,flush=True); n.append(nm); time.sleep(.5)
shot(*n); sheet(n,"n7_%s.jpg"%TAG,w=800); print(pos(),G.get("static:UnityEngine.Time","timeScale"))
