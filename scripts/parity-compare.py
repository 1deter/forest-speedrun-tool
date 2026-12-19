"""Compare T-0533 parity samples offline: vanilla A/A classification, then tool vs vanilla.

    python scripts/parity-compare.py --vanilla <dir> [--tool <dir>] [--path P1] [--show 15] [--json out.json]
    python scripts/parity-compare.py --vanilla <dir> --tool <dir> --path P12a --pool-sites   # P12 over its sites

Reads the ParitySampler's JSONL files (one per load; tools/ParitySampler)
under each folder, grouped by the header's path id. Every record becomes
flat "record.key.sub" fields: heavy@<reason>.*, statics@<reason>.<asm>.*,
cost@<reason>.*, light@<second since load>.*, event[i], header.*.

A/A (vanilla only): a field with the same value in every vanilla sample of
a path is deterministic - the tool must match it exactly; one that varies
is random or drift - the tool must match it in distribution. Counted per
system (the plan's 1-15; "meta" = stamps, hashes, the plugin list - never
judged).

T vs V (tasks/notes/T-0533.md, Numbers; author 2026-12-02): deterministic
fields must be equal in every tool sample (an exact diff is listed); a
varying numeric field gets a permutation test (two-sided, mean difference;
"different" at p < --alpha, default 0.01) and a bootstrap 90% CI of
T - V, "equivalent" when the CI sits inside +-10% of the vanilla mean
(--margin), else "undecided" (more samples) - or "n too small" when the
two sample sizes cannot give a permutation p below --alpha at all (3 vs 3:
p >= 0.1; the smallest reachable p is listed); with fewer than 2 samples a
side it is only screened against vanilla's range. A varying non-numeric
field: the tool's values must be among vanilla's ("unseen" otherwise).
The cannibal / family lists are unordered and judged through ai_summary.

P12, the new-game start (T-0771; tasks/notes/T-0533.md, P12 *The compare
rule*): a sample with the sampler's `planecrash` / `control` events gets
p12.* fields - p12.site and p12.plane_unix (the key and its second: not
judged), p12.control.since_plane (real seconds plane -> control: the
fast-forward changes it by design, not judged), p12.control.tsl /
time_of_day (the clocks at control). The two events are not event[i]
text. Its samples are grouped by "<path>@site<n>" (rule 1); the heavies
at control+5 / control+35 compare by reason like any other, and its
load-anchored records (load+N heavies, lights) move to p12.load.*, kept
but not judged (rule 2); a clock at control passes when the tool's value lies inside
vanilla's spread plus one fast-forward frame (CLOCK_TOL, rule 5:
"in range" / "out of range"). Its lights from control on are keyed by the
second after control (light@c+<n>, judged; round 5 - the sampler times
them from the load); the ones before control stay under p12.load.*.

--pool-sites (round 5; rules 3 and 4): one more table per P12 path over
every site with vanilla samples. A field deterministic at every site with
one value is site-independent: every tool sample must equal it. One
deterministic at every site with site-specific values is compared exactly
site by site. Anything else is random: a numeric field gets a permutation
test with the site as a block (side labels shuffled within a site; the
statistic is the mean over sites of mean(T) - mean(V)) and a bootstrap CI
drawn within site and side, verdicts as above; a non-numeric one must show
a value vanilla showed at that site ("seen" / "unseen"). **Cannibal
families, pickups and greebles are never pooled** (rule 4; WITHIN_SITE):
each site is judged alone with the per-site rule and the field takes the
worst site's verdict - "different" when any site is, with the sites named
(a blocked mean cancels site effects of opposite sign: round 5's mutantAI,
lower on the tool side at sites 0 and 4, higher at the rest). The clocks at
control are judged against vanilla's spread over all sites.

The anchor (T-0614): a sample's second 0 is the frame FinishGameLoad was
seen true, in real time - or, with the sampler's anchor.txt (header.
anchor_tsl), a fixed game time since the level load. Samples of two
anchors are never compared (an environment, like Steam). The sampler's
`spawn` events (each change of the cannibal / spawner counts in a sample's
first 20 s) are not event[i] text: they become spawn.first / spawn.full
(.tsl = game time since the level load, .since_load = the sample's clock)
for the first cannibal and the last change, spawn.steps, and
spawn.cannibals@tsl<x> - the count at fixed game times since the level
load (SPAWN_TSL), whatever the anchor.

Count maps (ai_summary.<group>.<key>, greebles.kind / saved_state,
census.by_type, cells.<type>.<cell>) hold only the keys seen: a key absent
from a sample is a count of 0 there, not a category (round 2 checker).
"""
import argparse
import json
import math
import os
import random
import re
import sys
from collections import OrderedDict, defaultdict

ABSENT = "<absent>"
META_TOP = {"t", "since_load", "frame", "game_time", "utc", "seq", "type", "tsl"}
META_HEADER = ("header.hashes", "header.plugins", "header.patchers", "header.harmony", "header.sampler",
               "header.side", "header.schema", "header.sample", "header.load_index", "header.path",
               "header.read_rules", "header.systems", "header.gaps", "header.cctor_check", "header.t",
               "header.since_load", "header.frame", "header.game_time", "header.utc", "header.preset.mtime",
               "header.tsl", "header.anchor_tsl")
UNORDERED = ("enemy_detail.cannibals", "enemy_detail.families")
# P12 (T-0771): the clocks at control and their tolerance - one fast-forward
# frame at x10 (0.33 s of game time, 0.05 degrees of the day; the notes' rule 5).
CLOCK_TOL = {"p12.control.tsl": 0.33, "p12.control.time_of_day": 0.05}
P12_META = ("p12.seen", "p12.site", "p12.plane_unix", "p12.control.since_plane", "p12.load.")
P12_EVENTS = ("planecrash", "control")
# T-0614: the cannibal count read off the `spawn` events at these game times since the level load.
SPAWN_TSL = (4.5, 5.0, 5.1, 5.2, 5.3, 5.4, 5.5, 5.75, 6.0, 7.0)
LOAD_ANCHORED = ("heavy@load+", "statics@load+", "cost@load+", "light@")
# heavy@<reason>.<map>.<key>: a count per key, absent = 0. The map's own key ("{}" when empty) is not judged.
COUNT_MAP = re.compile(r"^heavy@[^.]*\.(ai_summary\.[^.]+|greebles\.kind|greebles\.saved_state|census\.by_type|"
                       r"errors_total\.log_lines|"
                       r"cells\.(?!size_m)(?:TheForest\.Items\.World\.PickUp|[^.]+))(\..+)?$")
# T-0615: a method the tool patched shows in a caller chain as Harmony's copy,
# "Type.DMD<Type::Method>(args)" - read as the method it is, so both sides' info lines compare by name.
DMD_FRAME = re.compile(r"(?:[\w.]+\.)?DMD<(.+?)::(\w+)>\([^)]*\)")
ANIMAL_CELLS = ("animalAI", "lb_Bird", "AnimalSpawnController")
# Rule 4: cannibal families, pickups and greebles are always judged within a site (--pool-sites never pools them).
WITHIN_SITE = re.compile(r"^(?:heavy|light)@[^.]*\.(?:enemies|enemy_detail|ai_summary|greebles|greeble_manager)(?:[.\[]|$)|"
                         r"^heavy@[^.]*\.cells\.(?:mutantAI|TheForest\.Items\.World\.PickUp|GreebleZone)(?:\.|$)|"
                         r"^heavy@[^.]*\.census\.by_type\..*(?:mutant|PickUp|Greeble)")
SYSTEMS = ["1", "2", "3", "4", "5", "6", "7", "8", "9", "10", "11", "12", "13", "14", "15", "other", "meta"]
SYSTEM_NAMES = {"1": "player", "2": "PlayerStats", "3": "inventory", "4": "areas / scenes", "5": "mode / preset",
                "6": "time", "7": "weather", "8": "enemies", "9": "animals / birds", "10": "world / greebles",
                "11": "statics", "12": "engine", "13": "census", "14": "event registries", "15": "health / cost",
                "other": "other", "meta": "meta (not judged)"}


# ---------------------------------------------------------------- loading

def flatten(value, prefix, out):
    """Nested JSON into {"a.b[0].c": scalar}; an empty dict / list is one value."""
    if isinstance(value, dict):
        if not value:
            out[prefix] = "{}"
        for k in value:
            flatten(value[k], "%s.%s" % (prefix, k) if prefix else k, out)
    elif isinstance(value, list):
        if not value:
            out[prefix] = "[]"
        for i, v in enumerate(value):
            flatten(v, "%s[%d]" % (prefix, i), out)
    else:
        out[prefix] = value
    return out


def plain_caller(text):
    """An info line's "text @ caller < caller" with Harmony's DMD<Type::Method>(args) frames as Type.Method()."""
    return DMD_FRAME.sub(lambda m: "%s.%s()" % (m.group(1), m.group(2)), text)


def plain_log_lines(body):
    """errors_total.log_lines / log_first (sampler 0.3.1) with patched frames by name (plain_caller)."""
    total = body.get("errors_total")
    if not isinstance(total, dict):
        return body
    total = dict(total)
    if isinstance(total.get("log_lines"), dict):
        lines = {}
        for k, n in total["log_lines"].items():
            lines[plain_caller(k)] = lines.get(plain_caller(k), 0) + n
        total["log_lines"] = lines
    if isinstance(total.get("log_first"), list):
        total["log_first"] = [plain_caller(v) if isinstance(v, str) else v for v in total["log_first"]]
    return dict(body, errors_total=total)


def load_sample(lines):
    """One sample file's records -> (header dict, {field: value})."""
    recs = [json.loads(l) for l in lines if l.strip()]
    if not recs or recs[0].get("type") != "header":
        raise ValueError("no header record")
    header = recs[0]
    fields = {}
    flatten({k: v for k, v in header.items() if k != "type"}, "header", fields)
    reason_of = {}
    lights = set()
    seen = {}
    events = 0
    spawns = []
    control_at = None   # a P12 sample's control, in seconds since its load (None: no control event, or no stamp)
    for r in recs[1:]:
        if r.get("type") == "event" and r.get("what") == "control" and is_num(r.get("since_load")):
            control_at = r["since_load"]
            break
    for r in recs[1:]:
        kind = r.get("type")
        body = {k: v for k, v in r.items() if k not in META_TOP and k not in ("reason", "asm")}
        if kind == "heavy":
            reason = r.get("reason")
            seen[reason] = seen.get(reason, 0) + 1
            tag = reason if seen[reason] == 1 else "%s#%d" % (reason, seen[reason])   # periodic, periodic#2, ...
            reason_of[r.get("seq")] = tag
            flatten(plain_log_lines(body), "heavy@%s" % tag, fields)
        elif kind == "statics":
            reason = reason_of.get(r.get("seq"), r.get("seq"))
            flatten(body, "statics@%s.%s" % (reason, r.get("asm")), fields)
        elif kind == "heavy_cost":
            flatten(body, "cost@%s" % reason_of.get(r.get("seq"), r.get("seq")), fields)
        elif kind == "light":
            since = r.get("since_load", -1)
            if control_at is not None and is_num(since) and since >= control_at - 0.01:
                key = "light@c+%d" % int(round(since - control_at))   # rule 2: seconds after control
            else:
                key = "light@%d" % int(round(since))
            if key not in lights:   # the first light of a second wins
                lights.add(key)
                flatten(body, key, fields)
        elif kind == "event":
            if r.get("what") in P12_EVENTS:
                p12_fields(r.get("what"), r.get("detail"), fields)   # their own fields, not event[i] text
                continue
            if r.get("what") == "spawn":
                spawns.append(r)   # T-0614: fields of their own (spawn.*), below
                continue
            fields["event[%d]" % events] = "%s %s" % (r.get("what"), r.get("detail"))
            events += 1
    spawn_fields(spawns, fields)
    if "p12.seen" in fields:
        # Rule 2: a P12 sample is anchored on control; its load-anchored records are kept, not compared.
        for k in [k for k in fields if k.startswith(LOAD_ANCHORED) and not k.startswith("light@c+")]:
            fields["p12.load." + k] = fields.pop(k)
    return header, fields


def spawn_fields(spawns, fields):
    """The sampler's `spawn` events (T-0614) as fields: when the first cannibal and the last change
    of the counts came, on the level's clock (tsl) and on the sample's (since_load), and the
    cannibal count at fixed game times since the level load (SPAWN_TSL)."""
    steps = []   # (tsl, since_load, cannibals), in order
    for r in spawns:
        v = event_values(r.get("detail"))
        if isinstance(v.get("cannibals"), int) and v["cannibals"] >= 0 and is_num(r.get("tsl")):
            steps.append((r["tsl"], r.get("since_load"), v["cannibals"]))
    if not steps:
        return
    fields["spawn.steps"] = len(steps)
    first = next((s for s in steps if s[2] > 0), None)
    for name, s in (("first", first), ("full", steps[-1])):
        if s is not None:
            fields["spawn.%s.tsl" % name] = s[0]
            if is_num(s[1]):
                fields["spawn.%s.since_load" % name] = s[1]
    fields["spawn.cannibals"] = steps[-1][2]
    for at in SPAWN_TSL:
        if at < steps[0][0]:
            continue   # before the first read: not known
        fields["spawn.cannibals@tsl%s" % at] = [s[2] for s in steps if s[0] <= at][-1]


def event_values(detail):
    """'site=4 tsl=16.45 ...' -> {"site": 4, "tsl": 16.45}; '?' and text kept as text."""
    out = {}
    for part in (detail or "").split():
        if "=" not in part:
            continue
        k, v = part.split("=", 1)
        try:
            out[k] = int(v) if re.match(r"^-?\d+$", v) else float(v)
        except ValueError:
            out[k] = v
    return out


def p12_fields(what, detail, fields):
    """The sampler's P12 events (T-0771) as fields: the first planecrash and control of a sample."""
    if what not in P12_EVENTS:
        return
    fields["p12.seen"] = True   # a P12 sample, whatever its site reads
    v = event_values(detail)
    if what == "planecrash" and "p12.plane_unix" not in fields:
        if isinstance(v.get("unix"), int):
            fields["p12.plane_unix"] = v["unix"]
        if isinstance(v.get("site"), int):
            fields.setdefault("p12.site", v["site"])
    elif what == "control" and "p12.control.tsl" not in fields:
        if isinstance(v.get("site"), int):
            fields["p12.site"] = v["site"]   # the site at control wins: the plane's frame may read it before the draw
        for k in ("since_plane", "tsl", "time_of_day"):
            if k in v:
                fields["p12.control." + k] = v[k]


def group_key(path, fields):
    """A sample's group: its path, and for a P12 sample the site too (rule 1)."""
    site = fields.get("p12.site")
    if isinstance(site, int):
        return "%s@site%d" % (path, site)
    return path + "@site?" if "p12.seen" in fields else path   # no site read: kept apart, never pooled


def load_dir(folder):
    """Every *.jsonl under folder -> [(path id, header, fields, file)]."""
    out = []
    for dirpath, _dirs, files in os.walk(folder):
        for name in sorted(files):
            if not name.endswith(".jsonl"):
                continue
            full = os.path.join(dirpath, name)
            with open(full, encoding="utf-8") as f:
                try:
                    header, fields = load_sample(f.readlines())
                except ValueError as e:
                    print("parity-compare: skipped %s (%s)" % (full, e))
                    continue
            out.append((header.get("path"), header, fields, full))
    return out


# ---------------------------------------------------------------- systems

def system_of(key):
    if key.startswith(META_HEADER) or key.startswith(P12_META):
        return "meta"
    if key.startswith("p12.control."):
        return "6"
    if key.startswith("spawn."):
        return "8"
    if key.startswith("header."):
        if key.startswith("header.preset") or key.startswith("header.game"):
            return "5"
        if key == "header.load_s":
            return "15"
        if key == "header.timeScale":
            return "12"
        return "meta"
    if key.startswith("event["):
        return "4"
    if key.startswith("statics@"):
        return "11"
    if key.startswith("cost@"):
        return "15"
    m = re.match(r"^(heavy|light)@[^.]*\.([^.\[]+)(?:\.([^.\[]+))?", key)
    if not m:
        return "other"
    top, sub = m.group(2), m.group(3) or ""
    table = {"player": "1", "stats": "2", "inventory": "3", "area": "4", "in_endgame": "4", "scenes": "4",
             "active_scene": "4", "clock": "6", "weather": "7", "enemies": "8", "enemy_detail": "8",
             "ai_summary": "8", "plane": "10", "greeble_manager": "10", "greebles": "10", "census": "13",
             "engine": "12", "random": "12", "timeScale": "12", "events": "14", "playmaker_globals": "11",
             "errors_total": "15", "errors_new": "15", "frames": "15", "mem": "15", "cost_main_ms": "15",
             "sections_ms": "15"}
    if top == "cells":
        return "9" if sub in ANIMAL_CELLS else "10"
    return table.get(top, "other")


def count_map(key):
    """(is a count-map key, is the map's own key) - see COUNT_MAP."""
    m = COUNT_MAP.match(key)
    if not m:
        return False, False
    return m.group(2) is not None, m.group(2) is None


def value(sample, key):
    """A sample's value of key: a count-map key it lacks is 0, any other missing key ABSENT."""
    if key in sample:
        return sample[key]
    return 0 if count_map(key)[0] else ABSENT


def judged_keys(keys):
    """The keys judged: the count maps' own keys ("{}" or absent - the counts say it) are left out."""
    return set(k for k in keys if not count_map(k)[1])


def unordered(key):
    m = re.match(r"^heavy@[^.]*\.(.*)$", key)
    return bool(m) and m.group(1).startswith(UNORDERED)


# ---------------------------------------------------------------- statistics

def is_num(v):
    return isinstance(v, (int, float)) and not isinstance(v, bool) and not (isinstance(v, float) and math.isnan(v))


def mean(xs):
    return sum(xs) / float(len(xs))


def permutation_p(a, b, rounds=2000, seed=533):
    """Two-sided permutation p of mean(b) - mean(a)."""
    rng = random.Random(seed)
    obs = abs(mean(b) - mean(a))
    pool = list(a) + list(b)
    na = len(a)
    hits = 0
    for _ in range(rounds):
        rng.shuffle(pool)
        if abs(mean(pool[na:]) - mean(pool[:na])) >= obs - 1e-12:
            hits += 1
    return (hits + 1) / float(rounds + 1)


def min_permutation_p(na, nb):
    """The smallest two-sided p a permutation test of these sizes can give: the observed split (and its
    mirror, when the sizes are equal) out of C(na + nb, na) splits."""
    splits = math.factorial(na + nb) // (math.factorial(na) * math.factorial(nb))
    return (2.0 if na == nb else 1.0) / splits


def bootstrap_ci(a, b, level=0.90, rounds=2000, seed=535):
    """Percentile bootstrap CI of mean(b) - mean(a)."""
    rng = random.Random(seed)
    diffs = []
    for _ in range(rounds):
        ra = [a[rng.randrange(len(a))] for _ in a]
        rb = [b[rng.randrange(len(b))] for _ in b]
        diffs.append(mean(rb) - mean(ra))
    diffs.sort()
    lo = diffs[int(math.floor((1 - level) / 2 * rounds))]
    hi = diffs[min(rounds - 1, int(math.ceil((1 + level) / 2 * rounds)) - 1)]
    return lo, hi


def judge_random(v, t, margin_frac=0.10, alpha=0.01):
    """Verdict on one varying numeric field: dict(verdict, ...)."""
    mv = mean(v)
    out = {"v_mean": mv, "t_mean": mean(t), "n_v": len(v), "n_t": len(t)}
    if len(v) < 2 or len(t) < 2:
        out["verdict"] = "in range" if min(v) <= min(t) and max(t) <= max(v) else "out of range"
        return out
    margin = margin_frac * abs(mv)
    p = permutation_p(v, t)
    lo, hi = bootstrap_ci(v, t)
    min_p = min_permutation_p(len(v), len(t))
    out.update({"p": p, "ci90": (lo, hi), "margin": margin, "min_p": min_p})
    if p < alpha:
        out["verdict"] = "different"
    elif (margin > 0 and -margin <= lo and hi <= margin) or (margin == 0 and lo == 0 and hi == 0):
        out["verdict"] = "equivalent"
    elif min_p >= alpha:
        out["verdict"] = "n too small"   # "different" cannot fire at these sizes: more samples
    else:
        out["verdict"] = "undecided"
    return out


# ---------------------------------------------------------------- A/A and T vs V

def classify(samples):
    """{field: ("deterministic"|"varying", values)} over the vanilla samples of one path."""
    keys = set()
    for s in samples:
        keys.update(s)
    out = {}
    for k in judged_keys(keys):
        vals = [value(s, k) for s in samples]
        same = len(samples) >= 2 and all(v == vals[0] for v in vals)
        out[k] = ("deterministic" if same else "varying", vals)
    return out


def aa_table(classes):
    rows = OrderedDict((s, {"fields": 0, "deterministic": 0, "varying": 0, "unordered": 0}) for s in SYSTEMS)
    for k, (cls, _vals) in classes.items():
        r = rows[system_of(k)]
        r["fields"] += 1
        if unordered(k):
            r["unordered"] += 1
        else:
            r[cls] += 1
    return rows


def compare(classes, tool_samples, margin=0.10, alpha=0.01):
    """T vs V per field; returns {system: counters} and the itemised findings."""
    rows = OrderedDict((s, defaultdict(int)) for s in SYSTEMS)
    findings = {"exact_diff": [], "different": [], "out of range": [], "n too small": [], "unseen": [], "tool_only": []}
    tkeys = set()
    for s in tool_samples:
        tkeys.update(s)
    tkeys = judged_keys(tkeys)
    for k in sorted(tkeys - set(classes)):
        sysid = system_of(k)
        if sysid != "meta" and not unordered(k):
            rows[sysid]["tool only"] += 1
            findings["tool_only"].append(k)
    for k, (cls, vvals) in sorted(classes.items()):
        sysid = system_of(k)
        if sysid == "meta" or unordered(k):
            continue
        r = rows[sysid]
        tvals = [value(s, k) for s in tool_samples]
        if k in CLOCK_TOL and all(is_num(v) for v in vvals + tvals) and vvals and tvals:
            lo, hi = min(vvals) - CLOCK_TOL[k], max(vvals) + CLOCK_TOL[k]
            out = [tv for tv in tvals if not lo <= tv <= hi]
            if out:
                r["out of range"] += 1
                findings["out of range"].append((k, {"v_mean": mean(vvals), "t_mean": mean(tvals),
                                                     "n_v": len(vvals), "n_t": len(tvals)}))
            else:
                r["in range"] += 1
            continue
        if cls == "deterministic":
            bad = [tv for tv in tvals if tv != vvals[0]]
            if bad:
                r["exact diff"] += 1
                findings["exact_diff"].append((k, vvals[0], bad[0]))
            else:
                r["exact match"] += 1
            continue
        vnum = [v for v in vvals if is_num(v)]
        tnum = [v for v in tvals if is_num(v)]
        if len(vnum) == len(vvals) and len(tnum) == len(tvals) and vnum and tnum:
            j = judge_random(vnum, tnum, margin, alpha)
            r[j["verdict"]] += 1
            if j["verdict"] in ("different", "out of range", "n too small"):
                findings[j["verdict"]].append((k, j))
        else:
            seen = set(json.dumps(v, sort_keys=True) for v in vvals)
            new = [tv for tv in tvals if json.dumps(tv, sort_keys=True) not in seen]
            if new:
                r["unseen"] += 1
                findings["unseen"].append((k, new[0]))
            else:
                r["seen"] += 1
    return rows, findings


# ---------------------------------------------------------------- P12 over its sites (rules 3 and 4)

def site_stat(v_by_site, t_by_site):
    """The mean over sites of mean(T) - mean(V)."""
    return mean([mean(t_by_site[s]) - mean(v_by_site[s]) for s in v_by_site])


def blocked_permutation_p(v_by_site, t_by_site, rounds=1000, seed=533):
    """Two-sided permutation p of site_stat, the side labels shuffled within each site."""
    rng = random.Random(seed)
    sites = sorted(v_by_site)
    obs = abs(site_stat(v_by_site, t_by_site))
    pools = [(list(v_by_site[s]) + list(t_by_site[s]), len(v_by_site[s])) for s in sites]
    hits = 0
    for _ in range(rounds):
        total = 0.0
        for pool, nv in pools:
            rng.shuffle(pool)
            total += mean(pool[nv:]) - mean(pool[:nv])
        if abs(total / len(pools)) >= obs - 1e-12:
            hits += 1
    return (hits + 1) / float(rounds + 1)


def blocked_bootstrap_ci(v_by_site, t_by_site, level=0.90, rounds=1000, seed=535):
    """Percentile bootstrap CI of site_stat, drawn within site and side."""
    rng = random.Random(seed)
    sites = sorted(v_by_site)
    diffs = []
    for _ in range(rounds):
        total = 0.0
        for s in sites:
            a, b = v_by_site[s], t_by_site[s]
            total += mean([b[rng.randrange(len(b))] for _ in b]) - mean([a[rng.randrange(len(a))] for _ in a])
        diffs.append(total / len(sites))
    diffs.sort()
    return diffs[int(math.floor((1 - level) / 2 * rounds))], diffs[min(rounds - 1, int(math.ceil((1 + level) / 2 * rounds)) - 1)]


def judge_blocked(v_by_site, t_by_site, margin_frac=0.10, alpha=0.01):
    """Verdict on one random numeric field over the sites (rule 4): dict(verdict, ...)."""
    allv = [x for s in sorted(v_by_site) for x in v_by_site[s]]
    allt = [x for s in sorted(t_by_site) for x in t_by_site[s]]
    out = {"v_mean": mean(allv), "t_mean": mean(allt), "n_v": len(allv), "n_t": len(allt), "sites": len(v_by_site)}
    min_p = 1.0
    for s in v_by_site:
        min_p *= min_permutation_p(len(v_by_site[s]), len(t_by_site[s])) / (2.0 if len(v_by_site[s]) == len(t_by_site[s]) else 1.0)
    min_p = min(1.0, 2.0 * min_p)
    margin = margin_frac * abs(out["v_mean"])
    if allv == allt or (min(allv) == max(allv) == min(allt) == max(allt)):
        out.update({"p": 1.0, "ci90": (0.0, 0.0), "margin": margin, "min_p": min_p, "verdict": "equivalent"})
        return out
    p = blocked_permutation_p(v_by_site, t_by_site)
    lo, hi = blocked_bootstrap_ci(v_by_site, t_by_site)
    out.update({"p": p, "ci90": (lo, hi), "margin": margin, "min_p": min_p})
    if p < alpha:
        out["verdict"] = "different"
    elif (margin > 0 and -margin <= lo and hi <= margin) or (margin == 0 and lo == 0 and hi == 0):
        out["verdict"] = "equivalent"
    elif min_p >= alpha:
        out["verdict"] = "n too small"
    else:
        out["verdict"] = "undecided"
    return out


def within_site(key):
    """Rule 4: is this a field of the cannibal families, the pickups or the greebles (judged site by site)?"""
    return bool(WITHIN_SITE.match(key))


def judge_within_sites(v_by_site, t_by_site, margin_frac=0.10, alpha=0.01):
    """Verdict on one random numeric field judged at each site alone (rule 4): the worst site's.
    different (any site; `sites_different` names them, the numbers are the lowest-p site's) >
    out of range (a one-sample site outside vanilla's) > undecided > n too small > equivalent."""
    by = {}
    for s in sorted(v_by_site):
        j = judge_random(v_by_site[s], t_by_site[s], margin_frac, alpha)
        if j["verdict"] == "in range":       # one tool sample inside vanilla's spread: not judged yet
            j["verdict"] = "n too small"
        by[s] = j
    allv = [x for s in sorted(v_by_site) for x in v_by_site[s]]
    allt = [x for s in sorted(t_by_site) for x in t_by_site[s]]
    out = {"v_mean": mean(allv), "t_mean": mean(allt), "n_v": len(allv), "n_t": len(allt), "sites": len(by),
           "within_site": True, "by_site": dict((s, j["verdict"]) for s, j in by.items())}
    for verdict in ("different", "out of range", "undecided", "n too small"):
        hit = [s for s in sorted(by) if by[s]["verdict"] == verdict]
        if hit:
            worst = min(hit, key=lambda s: by[s].get("p", 1.0))
            out.update({"verdict": verdict, "site": worst, "sites_" + verdict.replace(" ", "_"): hit})
            if verdict in ("different", "out of range"):
                out.update({k: by[worst][k] for k in ("v_mean", "t_mean", "n_v", "n_t", "p", "ci90") if k in by[worst]})
            return out
    out["verdict"] = "equivalent"
    return out


def compare_pooled(v_sites, t_sites, margin=0.10, alpha=0.01):
    """T vs V of one P12 path over its sites. v_sites / t_sites: {site: [fields, ...]}; only sites with
    2 or more vanilla samples and a tool sample are judged. Returns (rows, findings, sites judged)."""
    sites = sorted(s for s in v_sites if len(v_sites[s]) >= 2 and t_sites.get(s))
    rows = OrderedDict((s, defaultdict(int)) for s in SYSTEMS)
    findings = {"exact_diff": [], "different": [], "out of range": [], "n too small": [], "unseen": [], "tool_only": []}
    if not sites:
        return rows, findings, sites
    classes = {s: classify(v_sites[s]) for s in sites}
    keys = set()
    for s in sites:
        keys.update(classes[s])
    tkeys = set()
    for s in sites:
        for f in t_sites[s]:
            tkeys.update(f)
    for k in sorted(judged_keys(tkeys) - keys):
        if system_of(k) != "meta" and not unordered(k):
            rows[system_of(k)]["tool only"] += 1
            findings["tool_only"].append(k)
    for k in sorted(keys):
        sysid = system_of(k)
        if sysid == "meta" or unordered(k):
            continue
        r = rows[sysid]
        vv = {s: [value(f, k) for f in v_sites[s]] for s in sites}
        tv = {s: [value(f, k) for f in t_sites[s]] for s in sites}
        allv = [x for s in sites for x in vv[s]]
        allt = [x for s in sites for x in tv[s]]
        if k in CLOCK_TOL and all(is_num(x) for x in allv + allt):
            lo, hi = min(allv) - CLOCK_TOL[k], max(allv) + CLOCK_TOL[k]
            if any(not lo <= x <= hi for x in allt):
                r["out of range"] += 1
                findings["out of range"].append((k, {"v_mean": mean(allv), "t_mean": mean(allt), "n_v": len(allv), "n_t": len(allt)}))
            else:
                r["in range"] += 1
            continue
        det = all(classes[s].get(k, ("varying",))[0] == "deterministic" for s in sites)
        if det:
            one = all(vv[s][0] == vv[sites[0]][0] for s in sites)
            r["site-independent" if one else "site-dependent"] += 1
            bad = [(s, x) for s in sites for x in tv[s] if x != vv[s][0]]
            if bad:
                r["exact diff"] += 1
                findings["exact_diff"].append((k, vv[bad[0][0]][0], bad[0][1], "site %d, %d of %d tool sample(s)" % (bad[0][0], len(bad), len(allt))))
            else:
                r["exact match"] += 1
            continue
        if all(is_num(x) for x in allv + allt):
            j = judge_within_sites(vv, tv, margin, alpha) if within_site(k) else judge_blocked(vv, tv, margin, alpha)
            r[j["verdict"]] += 1
            if j["verdict"] in ("different", "n too small", "out of range"):
                findings[j["verdict"]].append((k, j))
            continue
        new = [(s, x) for s in sites for x in tv[s]
               if json.dumps(x, sort_keys=True) not in set(json.dumps(v, sort_keys=True) for v in vv[s])]
        if new:
            r["unseen"] += 1
            findings["unseen"].append((k, new[0][1]))
        else:
            r["seen"] += 1
    return rows, findings, sites


def report_pooled(vanilla, tool, path_filter=None, show=15, margin=0.10, alpha=0.01, log=print):
    """--pool-sites: one table per P12 path over its sites."""
    result = {}
    v_by, t_by = defaultdict(lambda: defaultdict(list)), defaultdict(lambda: defaultdict(list))
    for store, samples in ((v_by, vanilla), (t_by, tool or [])):
        for p, _h, fields, _f in samples:
            if isinstance(fields.get("p12.site"), int):
                store[p][fields["p12.site"]].append(fields)
    cols = ["site-inde", "site-depe", "exact match", "exact diff", "equivalent", "different", "undecided", "n too small",
            "in range", "out of range", "seen", "unseen", "tool only"]
    names = {"site-inde": "site-independent", "site-depe": "site-dependent"}
    for p in sorted(v_by):
        if path_filter and p != path_filter:
            continue
        rows, findings, sites = compare_pooled(v_by[p], t_by.get(p, {}), margin, alpha)
        if not sites:
            continue
        nv = sum(len(v_by[p][s]) for s in sites)
        nt = sum(len(t_by[p][s]) for s in sites)
        log("\n== %s over %d site(s) %s: tool (%d sample(s)) vs vanilla (%d), the site as a block =="
            % (p, len(sites), ",".join(str(s) for s in sites), nt, nv))
        log("%-26s " % "system" + " ".join("%9s" % c[:9] for c in cols))
        for s, r in rows.items():
            if any(r.values()):
                log("%-26s " % (s + " " + SYSTEM_NAMES[s]) + " ".join("%9d" % r.get(names.get(c, c), 0) for c in cols))
        for name in ("exact_diff", "different", "out of range", "n too small", "unseen", "tool_only"):
            items = findings[name]
            if not items:
                continue
            log("  %s: %d (first %d)" % (name, len(items), min(show, len(items))))
            for it in items[:show]:
                if name == "exact_diff":
                    log("    %s  V=%s  T=%s  (%s)" % (it[0], fmt(it[1]), fmt(it[2]), it[3]))
                elif name == "unseen":
                    log("    %s  T=%s" % (it[0], fmt(it[1])))
                elif name == "tool_only":
                    log("    %s" % it)
                else:
                    j = it[1]
                    where = ""
                    if j.get("within_site"):
                        hit = j.get("sites_" + name.replace(" ", "_"), [])
                        where = "  (within a site: site %s; %s at %d of %d site(s): %s)" % (
                            j.get("site"), name, len(hit), j["sites"], ",".join(str(x) for x in hit))
                    log("    %s  V mean %.6g  T mean %.6g  %s%s" % (it[0], j["v_mean"], j["t_mean"],
                                                                 ("p %.4f" % j["p"]) if "p" in j else "n %d/%d" % (j["n_v"], j["n_t"]), where))
        result[p + "@pooled"] = {"sites": sites, "rows": rows, "findings": findings,
                                 "counts": {k: len(v) for k, v in findings.items()}}
    return result


# ---------------------------------------------------------------- report

def fmt(v):
    s = json.dumps(v) if not isinstance(v, str) else v
    return s if len(s) <= 60 else s[:57] + "..."


# The machine's state outside the game that changes what the game does (round 3, 2026-12-03): with the
# Steam client up SteamAPI initialises and the achievements / endgame events gain subscribers; without it
# they stay empty. Samples are compared only within one environment.
ENVIRONMENT = (("steam", "statics@load+5.Assembly-CSharp-firstpass.values.Steamworks.SteamAPI._initialized"),
               # T-0614: a sample's second 0 (absent = FinishGameLoad in real time, else game seconds since the level load)
               ("anchor", "header.anchor_tsl"))


def environment(fields):
    """(name, value) pairs of a sample's environment (ENVIRONMENT)."""
    # A P12 sample keeps its load+5 statics under p12.load.* (rule 2), the environment still reads them.
    return tuple((name, fields.get(key, fields.get("p12.load." + key, ABSENT))) for name, key in ENVIRONMENT)


def mixed_environment(samples):
    """The environment names whose value differs between these samples (sorted)."""
    seen = defaultdict(set)
    for f in samples:
        for name, v in environment(f):
            seen[name].add(json.dumps(v))
    return sorted(n for n, vals in seen.items() if len(vals) > 1)


def report(vanilla, tool, path_filter=None, show=15, margin=0.10, alpha=0.01, log=print):
    result = {}
    by_path = defaultdict(list)
    for p, _h, fields, f in vanilla:
        by_path[group_key(p, fields)].append((fields, f))
    tby_path = defaultdict(list)
    for p, _h, fields, f in tool or []:
        tby_path[group_key(p, fields)].append((fields, f))
    for p in sorted(by_path):
        if path_filter and p != path_filter and not p.startswith(path_filter + "@site"):
            continue
        vs = [x[0] for x in by_path[p]]
        mixed = mixed_environment(vs + [x[0] for x in tby_path.get(p, [])])
        if mixed:
            log("\n!! %s: the samples differ in their environment (%s) - split them before reading the result"
                % (p, ", ".join(mixed)))
        classes = classify(vs)
        rows = aa_table(classes)
        log("\n== %s: vanilla A/A over %d sample(s) ==" % (p, len(vs)))
        for _fields, f in by_path[p]:
            log("   " + os.path.basename(f))
        log("%-26s %8s %8s %8s %9s" % ("system", "fields", "determ.", "varying", "unordered"))
        for s, r in rows.items():
            if r["fields"]:
                log("%-26s %8d %8d %8d %9d" % (s + " " + SYSTEM_NAMES[s], r["fields"], r["deterministic"],
                                               r["varying"], r["unordered"]))
        result[p] = {"aa": rows, "vanilla_files": [f for _x, f in by_path[p]], "mixed_environment": mixed}
        ts = [x[0] for x in tby_path.get(p, [])]
        if not ts:
            continue
        trows, findings = compare(classes, ts, margin, alpha)
        cols = ["exact match", "exact diff", "equivalent", "different", "undecided", "n too small", "in range",
                "out of range", "seen", "unseen", "tool only"]
        log("\n-- %s: tool (%d sample(s)) vs vanilla (%d) --" % (p, len(ts), len(vs)))
        for _fields, f in tby_path[p]:
            log("   " + os.path.basename(f))
        log("%-26s " % "system" + " ".join("%9s" % c[:9] for c in cols))
        for s, r in trows.items():
            if any(r.values()):
                log("%-26s " % (s + " " + SYSTEM_NAMES[s]) + " ".join("%9d" % r.get(c, 0) for c in cols))
        for name in ("exact_diff", "different", "out of range", "n too small", "unseen", "tool_only"):
            items = findings[name]
            if not items:
                continue
            log("  %s: %d (first %d)" % (name, len(items), min(show, len(items))))
            for it in items[:show]:
                if name == "exact_diff":
                    log("    %s  V=%s  T=%s" % (it[0], fmt(it[1]), fmt(it[2])))
                elif name == "unseen":
                    log("    %s  T=%s" % (it[0], fmt(it[1])))
                elif name == "tool_only":
                    log("    %s" % it)
                else:
                    j = it[1]
                    log("    %s  V mean %.4g  T mean %.4g  %s%s" % (it[0], j["v_mean"], j["t_mean"],
                                                               ("p %.4f" % j["p"]) if "p" in j else "n %d/%d" % (j["n_v"], j["n_t"]),
                                                               ("  (smallest reachable p %.3f)" % j["min_p"]) if "min_p" in j else ""))
        result[p]["tv"] = {"rows": trows, "counts": {k: len(v) for k, v in findings.items()},
                           "tool_files": [f for _x, f in tby_path[p]]}
    return result


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--vanilla", required=True, help="folder of vanilla samples (searched recursively)")
    ap.add_argument("--tool", help="folder of tool samples")
    ap.add_argument("--path", help="only this path id (P1, P2, ...)")
    ap.add_argument("--margin", type=float, default=0.10, help="equivalence margin, a share of the vanilla mean")
    ap.add_argument("--alpha", type=float, default=0.01, help="permutation p below which a field is different")
    ap.add_argument("--show", type=int, default=15, help="findings listed per kind")
    ap.add_argument("--json", help="write the tables here too")
    ap.add_argument("--pool-sites", action="store_true",
                    help="P12: one more table per path over its sites (site-independent fields pooled, the site as a block)")
    args = ap.parse_args(argv)
    vanilla = [x for x in load_dir(args.vanilla) if x[1].get("side") == "vanilla"]
    tool = [x for x in load_dir(args.tool) if x[1].get("side") == "tool"] if args.tool else None
    if not vanilla:
        print("parity-compare: no vanilla samples under %s" % args.vanilla)
        return 2
    res = report(vanilla, tool, args.path, args.show, args.margin, args.alpha)
    if args.pool_sites:
        res.update(report_pooled(vanilla, tool, args.path, args.show, args.margin, args.alpha))
    if args.json:
        with open(args.json, "w", encoding="utf-8") as f:
            json.dump(res, f, indent=1, default=str)
    return 0


if __name__ == "__main__":
    sys.exit(main())
