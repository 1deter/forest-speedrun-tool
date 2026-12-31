for i in(1,2):
    TAG="-b%d"%i
    for k in("Club","Stick","Rock"): take(k)
    show("lying after taking",loose(30)); restart("s2b-restart%d"%i)
