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


def hit_by(r, kind, want, seconds=60):
    """The hit of the kind `want` once the log names it for a hit; after the time the last other kind that hit him, or None. Those called
    before may still be about: the run file has nothing to clear them with. He is kept whole meanwhile."""
    clock, mark, end = r.shared("05_clock_start"), r.log.mark(), time.time() + seconds
    spawn(r, kind)
    came, kinds = time.time(), []
    while time.time() < end:
        if time.time() - came > 15:   # it may have run off: one more beside him
            spawn(r, kind)
            came = time.time()
        r.g.run(*(clock.angry(r.g) + list(HEAL)), errors_ok=True)
        kinds = re.findall(r"Game event: hit-by-enemy \((\w+)\)", r.log.since(mark))
        if any(want.lower() in k.lower() for k in kinds):
            return [k for k in kinds if want.lower() in k.lower()][0]
        time.sleep(0.15)
    return kinds[-1] if kinds else None
