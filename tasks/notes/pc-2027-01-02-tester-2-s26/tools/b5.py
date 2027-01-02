# what the trigger asks for (he stands on the platform, his hand in the trigger) given by the bridge, then the real Take
def onit():
    atc(); g.run("set %s CraneTrigger._floor.enabled true"%c,"call %s CraneTrigger.GrabEnter"%c,"wait 0.2",errors_ok=True)
onit(); cs("at it"); T_(); cs("Take"); r.shot("k1"); g.run("axis Vertical 1 2","wait 2.1"); cs("up 2 s"); g.run("axis Vertical -1 1","wait 1.1"); cs("down 1 s"); r.shot("k2"); T_(); cs("Take again"); walk()
# Quick load, RESTART, Go while on it
g.run("tp 650 %.2f -700 270"%(LAND[1]+.2),"wait 1.2"); g.run("capture e2e-s26-crane",timeout=240); g.run("wait 1")
onit(); T_(); cs("on it"); mk=r.mark(); g.run("restore e2e-s26-crane","wait 1",timeout=240); cs("QUICK LOAD"); walk(); cs("after the walk"); show(says(mk))
r.shot("k3"); sheet("k",["k1","k2","k3"],3,".png"); i=Image.open(r.folder/"k.jpg"); i.resize((1200,int(i.height*1200/i.width))).save("C:/ForestCopies/s26-k.jpg")
