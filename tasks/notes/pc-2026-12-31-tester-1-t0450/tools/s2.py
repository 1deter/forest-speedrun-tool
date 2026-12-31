for i in(1,2):
    take("Club"); take("Stick")
    if i==2: take("Rock")
    restart("s2-restart%d"%i)
for k in("Club","Stick","Rock"): take(k)
restart("s2-restart3")
