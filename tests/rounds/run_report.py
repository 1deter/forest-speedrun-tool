"""What the rounds with official runs share (r.shared("run_report")): the run's log on the local site, the enemies near him."""
import json
import re
import time

import e2e

ME = "static:TheForest.Utils.LocalPlayer"
HEAL = ("set player PlayerStats.HealthTarget 100", "set player PlayerStats.Health 100")


def sending(r):
    """Runs and their logs go out for this step, to the round's own site alone."""
    upload = r.g.mod("upload")
    url = r.g.get(e2e.PLUGIN, upload + "._url.Value").strip('"')
    if not r.site or url.rstrip("/") != r.site.url.rstrip("/"):
        r.stop("the game's site is not the round's own: nothing is sent")
    for name in ("_enabled", "_attemptsOn"):
        r.set("upload", name + ".Value", "true")


def on_site(r, attempt):
    """What the site says of an attempt once its log is in: its page's own answer."""
    found = {}

    def there():
        code, text = r.site.http("GET", "/api/attempts/" + attempt, admin=True)
        if code == 200 and json.loads(text).get("ended"):
            found.update(json.loads(text))
        return found
    r.until("the log of %s on the local site" % attempt, there, 90)
    return found


def marks(r, attempt):
    """The marks and buildings of the run the attempt became."""
    code, text = r.site.http("GET", "/api/attempts/%s/marks" % attempt, admin=True)
    got = json.loads(text) if code == 200 else {}
    if not got.get("events") and not got.get("buildings"):
        r.stop("the site has no saved run for %s (%s)" % (attempt, code))
    return got


def words(found):
    """The findings' text, one string."""
    return " ".join(f.get("text", "") for f in found.get("findings") or [])


def spawn(r, kind, near=6):
    """One enemy of the game's own kind beside him."""
    clock = r.shared("05_clock_start")
    made = clock.handle(r, r.g.run("call static:UnityEngine.Resources Load instantMutantSpawner")[0])
    x, y, z = e2e.parse_vec(r.g.get("player", "Transform.position"))
    try:
        r.g.run("set %s spawnMutants.amount_%s 1" % (made, kind), "set %s Transform.position %.2f,%.2f,%.2f" % (made, x - near, y + 1, z + near / 2.0),
                "call static:UnityEngine.Object Instantiate %s" % made)
    finally:
        r.g.run("set %s spawnMutants.amount_%s 0" % (made, kind), errors_ok=True)


def hit_by(r, kind, seconds=45):
    """The kind the log names for the next hit; None after the time. He is kept whole meanwhile."""
    clock, mark, end = r.shared("05_clock_start"), r.log.mark(), time.time() + seconds
    spawn(r, kind)
    came = time.time()
    while time.time() < end:
        if time.time() - came > 15:   # it may have run off: one more beside him
            spawn(r, kind)
            came = time.time()
        r.g.run(*(clock.angry(r.g) + list(HEAL)), errors_ok=True)
        m = re.search(r"Game event: hit-by-enemy \((\w+)\)", r.log.since(mark))
        if m:
            return m.group(1)
        time.sleep(0.15)
    return None


def no_enemies(r):
    tool = re.search(r"(?m)^(#-?\d+)", "\n".join(r.g.run("find DebugConsole 5000 all")[0].lines))
    if not tool:
        r.stop("the game's own console was not found")
    r.g.run("call %s DebugConsole._killallenemies on" % tool.group(1), *HEAL)
    r.g.run("wait 3")
