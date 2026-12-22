"""feet3.py: WATCH of the comparison run itself (its dots are drawn), three seconds in three views, line and dot heights"""
import wp
S="s-19a000000001"; P="C:/ForestCopies/x3/"; M="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
L=["R.Stop","select "+S,"restart "+S,"waitidle 20","wait 1.5","call %s.ToggleReplayCamera"%M,"wait 2.5","R.State","call static:RD517Li Lines","call static:RD517Li Line ref %sout/fe_ref2.txt"%P]
for i in range(4): L+=["get %s._lines.MarkerPos[%d]"%(M,i)]
for t in(0.3,2.0,3.7):
    for v in("FirstPerson","ThirdPerson","Free"): L+=["R.At %s %s 100"%(t,v),"wait 0.6","shot ff%s_%s"%(str(t).replace(".",""),v[:2]),"wait 0.1"]
wp.go("\n".join(L),60)
