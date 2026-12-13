"""Inventory frame rate (T-0517): open, the game's 60 fps cap gives way to the runner's own Max FPS; closed, the same."""
import e2e

NAME = "inventory at the runner's frame rate, no 60 fps cap"
SMOKE = False
TASKS = ["T-0517"]

APP = "static:UnityEngine.Application"
PREFS = "static:PlayerPreferences"
INV = "static:TheForest.Utils.LocalPlayer"


def run(t):
    g = t.game
    t.check(e2e.in_game(g), "in the world (Slot 1 loaded by the launch journey)")
    mark = t.log.mark()
    own = g.get(PREFS, "MaxFrameRate")
    t.check(own != "", "PlayerPreferences.MaxFrameRate reads", own)
    t.check("Inventory frame rate: the inventory runs at the runner's own" in t.log.since(0),
            "the patch's startup line in LogOutput.log")

    # Open (0.05 s later the game's PauseTimeInInventory sets 60; the postfix puts the runner's back).
    g.run("call %s Inventory.ToggleInventory" % INV, "wait 1")
    try:
        t.check(g.get(INV, "Inventory.CurrentView") == "Inventory", "the inventory is open", g.get(INV, "Inventory.CurrentView"))
        cap = g.get(APP, "targetFrameRate")
        t.check(cap == own, "inventory open: targetFrameRate %s = the runner's Max FPS" % cap, "60 means the cap is still on")
    finally:
        g.run("call %s Inventory.Close" % INV, "wait 1")
    t.check(g.get(APP, "targetFrameRate") == own, "inventory closed: targetFrameRate = the runner's Max FPS")
    t.check("Inventory frame rate: the runner's setting could not be put back" not in t.log.since(mark),
            "no failure line while it was open")
