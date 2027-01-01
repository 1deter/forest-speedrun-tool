# step 7: when after RESTART the pot that belongs there is in the list again, by the game's time and the real one; then the same with no pot on the fire
def when(tag):
    g.run("restart e2e-t2860-two",timeout=300); t0=time.time(); o=[]
    while time.time()-t0<7:
        q=g.run("find Pot_1_PickUP_Dynamic","type PickUp 60 all max=80",R33.NOW,errors_ok=True); k=(" ".join(l.strip() for l in q[0].lines if "#" in l)[:90]," ".join(re.sub(r"\s+"," ",l) for l in q[1].lines if "Pot" in l)[:110])
        if not o or o[-1][1]!=k: o.append((round(time.time()-t0,2),k))
        g.run("wait 0.1")
    show(tag); [show("  ",z) for z in o]
when("first"); when("second")
