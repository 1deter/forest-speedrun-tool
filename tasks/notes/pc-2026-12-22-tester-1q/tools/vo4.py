"""vo3.py views|esc|none <hold>: enemies after a replay left after <hold> s"""
import sys; ARGV=list(sys.argv); exec(open("w1.py").read().split("made=[]")[0]); TAGP="vq"; from bb import bc
how,h=ARGV[1],float(ARGV[2])
T="get static:TheForestAtmosphere Instance.TimeOfDay"
R(["tab close","restart zzzn","wait 5"]); bc("before"); print(R([T])[-60:])
if how!="none": p=w("zzt119w",0); 
if how=="views": key(F2); time.sleep(.5); R(["tab settings","wait .3"]); click(702,190); time.sleep(.4)
R(["set static:TheForestAtmosphere Instance.TimeOfDay "+ARGV[3]]); t0=time.time()
while time.time()-t0<h: time.sleep(min(4,h)); bc(" +%.0f"%(time.time()-t0)) if h>5 else 0
if how=="views": click(738,344); time.sleep(.5); key(F2)
if how=="esc": key(ESC)
for k in range(4): bc("left +%d"%k); time.sleep(1.2)
print([x[-70:] for x in log(p,"camera: off|replay ended")] if how!="none" else "",G("static:TheForestAtmosphere Instance.TimeOfDay")); time.sleep(3); bc("end")
if how=="views": key(F2); time.sleep(.5); R(["tab settings","wait .3"]); click(702,190); time.sleep(.4); click(738,344); time.sleep(.4); sh("v"); key(F2)
