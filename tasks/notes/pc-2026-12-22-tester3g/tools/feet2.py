"""feet2.py: lines and dots on; WATCH feet_a, paused at three seconds in the three views; heights of every line in the replay"""
import wp,sys
S="s-19a000000001"; P="C:/ForestCopies/x3/"
L=["R.Stop","setting views.lines on","setting views.lines.show on","select "+S,"restart "+S,"waitidle 20","wait 1.5","call static:RD517Li Lines","shot fe_start",
"R.Watch %sruns/feet_a.run %s"%(P,S),"wait 2.5","call static:RD517Li Lines"]+["call static:RD517Li Line %s %sout/fe_%s.txt"%(w,P,w) for w in("ref","cur","fail","path")]
for t in(1.2,3.0,5.0):
    for v in("FirstPerson","ThirdPerson","Free"): L+=["R.At %s %s 100"%(t,v),"wait 0.6","shot fe%s_%s"%(str(t).replace(".",""),v[:2]),"wait 0.1"]
L+=["R.State","R.Stop"]
wp.go("\n".join(L),60)
