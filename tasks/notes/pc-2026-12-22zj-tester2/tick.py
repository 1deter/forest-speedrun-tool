"""tick.py [off list|all] : the OVERLAY FEATURES ticks as a click sets them"""
import b,sys
off=[] if sys.argv[1]=="all" else sys.argv[1].split(",")
for c,r in b.run("\n".join("setting features.%s %s"%(x,"off" if x in off else "on") for x in("Timing","Views","Collectibles","Paint","Game","Online")),20):
    if "->" in " ".join(r) or "rror" in " ".join(r): print(" ".join(r)[:160])
