# as piece 11 began: fresh out of a cave, then the camp
g.run("release all","tp 1283.92 -70.59 612.88","wait 5","tp %.2f %.2f %.2f 270"%FAR,"wait 5"); show(feet()); stand_there(); g.run("wait 2"); r.shot("13-a"); a0=around("fresh out of a cave"); g.run("wait 15"); a=around("20 s later"); differ(a0,a); r.shot("13-b")
