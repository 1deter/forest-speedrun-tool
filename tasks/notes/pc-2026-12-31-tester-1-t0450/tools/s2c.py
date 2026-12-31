for i in(1,2):
    TAG="-c%d"%i
    for k in("Stick","Club","Rock"): take(k)
    show("lying after taking",loose(30)); restart("s2c-restart%d"%i)
