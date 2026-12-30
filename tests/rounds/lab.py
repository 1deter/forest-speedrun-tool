"""The endgame's lab for the rounds (r.shared("lab")), from a save on land: its scene loaded by the game's own trigger, a room
of it drawn, and out of it again when the step ends."""
import re

import e2e

DOOR = (147, -405, 1289.94)       # the vault entrance, inside the box of LoadEndgame (T-0536.md)
HOME = ("tp 650 95.2 -693 270", "wait 3")      # the plugin's tp leaves the endgame as walking out does


def side(r):
    return r.shared("side_by_side")


def loaded(r):
    return "True" in "".join(r.g.run("call static:ForestOverlay.Game.EndgameLoader Settled", errors_ok=True)[0].lines)


def load(r):
    """The endgame's scene, from a save on land, by the game's own trigger. It is switched off till the vault door opens, and
    a ForceLoad while it is off sticks in _runningAction, after which no other call loads anything (T-0536.md): on first."""
    s, g = side(r), r.g
    if loaded(r):
        return
    g.run("tab close", "tp %.2f %.2f %.2f 180" % DOOR, "wait 4")
    row = next((l for l in g.run("type SceneLoadTrigger all max=10")[0].lines if "LoadEndgame" in l), "")
    m = re.search(r"#-?\d+", row)
    if not m:
        return r.stop("the endgame's trigger was not found")
    h, up = m.group(0), ""
    for _ in range(6):                # it and what it hangs on, to the top
        on = g.run("get %s Transform%s.gameObject.activeSelf" % (h, up), errors_ok=True)[0]
        if on.error or not on.lines:
            break
        if s.value(on) == "False":
            r.undo("call %s Transform%s.gameObject.SetActive false" % (h, up))
            g.run("call %s Transform%s.gameObject.SetActive true" % (h, up))
        up += ".parent"
    g.run("wait 0.5")
    if g.get(h, "Transform.gameObject.activeInHierarchy") != "True":
        return r.stop("the endgame's trigger stays off (looked at it and %d above it), so nothing was loaded" % up.count("parent"))
    r.undo(*HOME, "call %s SceneLoadTrigger.ForceUnload" % h, "wait 8")      # played before the lines above: leaving needs the trigger on
    g.run("set %s SceneLoadTrigger._runningAction None" % h, "call %s SceneLoadTrigger.SetCanLoad true" % h, "call %s SceneLoadTrigger.ForceLoad" % h, "wait 2", timeout=120)
    r.until("the endgame's scene", lambda: loaded(r), 40)
    g.run("call %s SceneLoadTrigger.SetCanLoad false" % h)      # he leaves the box forwards, which asks for the load once more


def draw(r, word):
    """An area's walls are drawn once it is entered; he came by a teleport, so it is entered by its own call."""
    names = [l for l in r.g.run("type AreaMembers all max=60", errors_ok=True)[0].lines if "#" in l]
    m = re.search(r"#-?\d+", next((l for l in names if word in l.lower()), ""))
    if m:
        r.g.run("call %s Area.OnEnter null" % m.group(0), "wait 1", errors_ok=True)
    else:
        print("no area with %s in its name, so it stays undrawn; there are:" % word, [l.strip()[:70] for l in names])
