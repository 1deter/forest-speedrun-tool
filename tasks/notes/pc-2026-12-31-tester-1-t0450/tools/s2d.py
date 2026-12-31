quick(S+"-src","s2d-0")
for i in(1,2):
    TAG="-e%d"%i
    for k in("Stick","Club"): take(k)
    show("lying after taking",loose(30)); restart("s2d-restart%d"%i)
