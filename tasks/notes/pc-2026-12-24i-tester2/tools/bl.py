from bkc import *
# 3: paused before the bush (it is free 6 s), then one jump in small steps to the standing part, paused, then play
R_(*to(3,"false"),"wait 6",*to(12.0,"true"),"wait .3"); 
for k in range(1,16): R_(*to(12.0+k*.2,"true"),"wait .05")
case("steps",["wait .1"],15.5,1,3)
# 4: own body 100 m off, straight into the standing part
esc(); time.sleep(1); R_("tp 560 130 -780 0","wait 3"); print("own at",G.pos()); watch(); case("hundred",["wait .1"],15.5,1,4)
# 5: quick load / restart while standing in it
R_("restart "+"e2e-bush3","wait 1.5",timeout=60); print("after restart, replay on",on_(),said(R_("get ForestOverlay.BushVisitor Transform.position")[0])); time.sleep(4.5); R_("tp 664 95.1 -693.5 60","wait 1.5","shot ul_r",F+"BRec %s/ul.txt 9"%OUT.as_posix(),"wait .1",F+"Stop"); print([l.strip() for l in open(OUT/"ul.txt")][:6]); shots(OUT,["ul_r"]); rows("ul.jpg",[["fa_u4","uk_steps_b","uk_hundred_a","uk_hundred_b","ul_r"]]); logs_(L)
