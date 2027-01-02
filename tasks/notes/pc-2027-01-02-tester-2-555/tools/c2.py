# the branch before the trunk at 830 m: the live place after 5 and 15 s, coming from far as the run did
R31=r.shared("31_far_things"); x.calm(r)
g.run(R31.at(R31.PLAIN),"wait 5"); r.shot("live-5"); g.run("wait 9"); r.shot("live-15")
b(*["type %s 12 max=12"%k for k in ("LOD_Bush","CutSappling","LOD_Trees","LOD_Rocks")])
