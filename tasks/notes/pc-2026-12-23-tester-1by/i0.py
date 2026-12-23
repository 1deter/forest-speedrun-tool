from ra import *
def tp(x,z,k): return ["tp %s 95.6 %s 0 10"%(x,z),"wait .3","~Bu Make "+k,"wait .7","~Bu Place","wait .5","~Bu Build","wait .4"]
if __name__=="__main__":
    q(["tab close","restart "+S,"waitidle 20"])
    for x,k in ((640,"DryingRack"),(648,"WeaponRack"),(656,"Garden"),(664,"Fire"),(672,"FireStand")): say(tp(x,-690,k),150)
    say(["wait .5","tp 656 97 -694 0 12","wait .8","shot i0","wait .3"]); Image.open(BR+r"\i0.png").convert("RGB").resize((960,540)).save("../out/i0.jpg",quality=78)
    print(val(q(["call static:RD%s ListC"%("719Bu")]))[-300:])
