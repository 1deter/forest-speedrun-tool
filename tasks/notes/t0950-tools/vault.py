import sys, re, time
from br import *
DT = "EndgameEntrance/keypadDoor_animate/doorTrigger"
def sample(n, on):
    bridge(["restore t0952-vault load", "wait 4", "set static:Cheats GodMode true",
            "call static:TheForest.Utils.LocalPlayer Inventory.AddItem 210 1 true false null",
            "set static:ForestOverlay.Game.EndgameLoader _inRuns %s" % ("true" if on else "false"),
            "tp 50.3 -383.0 1328.8 0", "wait 3"], timeout=300)
    pos = log_size()
    b = blocks(bridge([SPK, GCC, FR, "press Take", "wait 25", FR, SPK, GCC,
                       "get %s activateKeypadDoor.doorOpen" % DT,
                       "call static:ForestOverlay.Game.EndgameLoader LabLoaded",
                       "get static:ForestOverlay.Game.EndgameLoader _inRuns"], timeout=200))
    time.sleep(3)
    frs = [num(x[1]) for x in b if x[0] == FR]; gcs = [num(x[1]) for x in b if x[0] == GCC]
    sp = log_since(pos, r"Spikes: ")[-1].split("Spikes: ", 1)[1]
    ev = log_since(pos, r"Game event: vault-door frame")
    fe = int(re.search(r"frame (\d+)", ev[-1]).group(1)) if ev else None
    print("== door %d  switch %s  press frame %d, vault-door event frame %s, %d frames in 25 s, GC +%d" % (n, "ON" if on else "OFF", frs[0], fe, frs[-1] - frs[0], gcs[-1] - gcs[0]))
    print("   frames >= 50 ms (offset from press:ms): " + (", ".join("%+d:%s" % (int(f) - frs[0], ms) for ms, f in re.findall(r"(\d+) ms \(frame (\d+)\)", sp)) or "none"))
    print("   " + " | ".join(" ".join(x[1]).strip()[:60] for x in b[-4:-1]))
    for l in log_since(pos, r"Performance: endgame|Load timing: (hitch|scene 'endgame|Unload|GC)"):
        print("   log: " + re.sub(r"^\[Info\s*:ForestOverlay\] ", "", l)[:260])
    sys.stdout.flush()
for n, c in enumerate(sys.argv[1]):
    sample(n, c == "1")
bridge(["set static:ForestOverlay.Game.EndgameLoader _inRuns true"])   # as the practice file has it (T-2210)
