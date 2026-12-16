"""Compare T-0533 parity samples offline: vanilla A/A classification, then tool vs vanilla.

    python scripts/parity-compare.py --vanilla <dir> [--tool <dir>] [--path P1] [--show 15] [--json out.json]
    python scripts/parity-compare.py --vanilla <dir> --tool <dir> --path P12a --tool-path P12c1   # T after a death vs V fresh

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
"in range" / "out of range").

Round 5 (rules 2-4):
- Lights from control (rule 2): a P12 sample's light records at or after
  its control event become light@control+N, N = whole seconds after
  control (the records' own `t`; the first of a second wins, the light the
  sampler writes at control is +0). The sampler restarts its 1 s light
  timer at control (0.2.1), so N is exact to a frame; samples of an older
  sampler keep the load's phase and are keyed to the nearest second -
  p12.light_phase (meta, printed per side) is what was rounded away.
- Pooling (rule 3), "<path>@pooled", printed after a path's sites when it
  has two or more: a field deterministic at every site with 2+ vanilla
  samples and one value over all of them is site-independent - every tool
  sample at any site (also one vanilla never drew) must equal it; a field
  deterministic per site with different values is judged site by site
  (above); the rest is random.
- The blocked permutation (rule 4): a random numeric field is judged over
  all sites at once with the site as a block - the statistic is the
  weighted mean of the per-site differences T - V (weight n_v n_t / (n_v +
  n_t)), side labels are shuffled within a site only, the bootstrap
  resamples within a site and side; verdicts as above. Enemies, pickups
  and greebles (systems 8 and 10) are never pooled: "within site". The
  clocks at control are also checked against vanilla's spread over all
  sites.
- --tool-path X with --path Y: the tool's samples of path X are compared
  against vanilla's of path Y (P12c's game after a death against P12a's
  fresh start).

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
META_TOP = {"t", "since_load", "frame", "game_time", "utc", "seq", "type"}
META_HEADER = ("header.hashes", "header.plugins", "header.patchers", "header.harmony", "header.sampler",
               "header.side", "header.schema", "header.sample", "header.load_index", "header.path",
               "header.read_rules", "header.systems", "header.gaps", "header.cctor_check", "header.t",
               "header.since_load", "header.frame", "header.game_time", "header.utc", "header.preset.mtime")
UNORDERED = ("enemy_detail.cannibals", "enemy_detail.families")
# P12 (T-0771): the clocks at control and their tolerance - one fast-forward
# frame at x10 (0.33 s of game time, 0.05 degrees of the day; the notes' rule 5).
CLOCK_TOL = {"p12.control.tsl": 0.33, "p12.control.time_of_day": 0.05}
P12_META = ("p12.seen", "p12.site", "p12.plane_unix", "p12.control.since_plane", "p12.load.", "p12.light_phase")
# Rule 4: cannibal families, pickups and greebles are always judged within a site.
WITHIN_SITE = ("8", "10")
P12_EVENTS = ("planecrash", "control")
LOAD_ANCHORED = ("heavy@load+", "statics@load+", "cost@load+", "light@")
# heavy@<reason>.<map>.<key>: a count per key, absent = 0. The map's own key ("{}" when empty) is not judged.
COUNT_MAP = re.compile(r"^heavy@[^.]*\.(ai_summary\.[^.]+|greebles\.kind|greebles\.saved_state|census\.by_type|"
                       r"cells\.(?!size_m)(?:TheForest\.Items\.World\.PickUp|[^.]+))(\..+)?$")
ANIMAL_CELLS = ("animalAI", "lb_Bird", "AnimalSpawnController")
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
    light_recs = []    # (t, body) of every light: P12's lights are keyed from control once it is known
    control_t = None
    seen = {}
    events = 0
    for r in recs[1:]:
        kind = r.get("type")
        body = {k: v for k, v in r.items() if k not in META_TOP and k not in ("reason", "asm")}
        if kind == "heavy":
            reason = r.get("reason")
            seen[reason] = seen.get(reason, 0) + 1
            tag = reason if seen[reason] == 1 else "%s#%d" % (reason, seen[reason])   # periodic, periodic#2, ...
            reason_of[r.get("seq")] = tag
            flatten(body, "heavy@%s" % tag, fields)
        elif kind == "statics":
            reason = reason_of.get(r.get("seq"), r.get("seq"))
            flatten(body, "statics@%s.%s" % (reason, r.get("asm")), fields)
        elif kind == "heavy_cost":
            flatten(body, "cost@%s" % reason_of.get(r.get("seq"), r.get("seq")), fields)
        elif kind == "light":
            key = "light@%d" % int(round(r.get("since_load", -1)))
            if key not in lights:   # the first light of a second wins
                lights.add(key)
                flatten(body, key, fields)
            light_recs.append((r.get("t"), body))
        elif kind == "event":
            if r.get("what") in P12_EVENTS:
                if r.get("what") == "control" and control_t is None:
                    control_t = r.get("t")
                p12_fields(r.get("what"), r.get("detail"), fields)   # their own fields, not event[i] text
                continue
            fields["event[%d]" % events] = "%s %s" % (r.get("what"), r.get("detail"))
            events += 1
    if "p12.seen" in fields:
        # Rule 2: a P12 sample is anchored on control; its load-anchored records are kept, not compared.
        for k in [k for k in fields if k.startswith(LOAD_ANCHORED)]:
            fields["p12.load." + k] = fields.pop(k)
        control_lights(light_recs, control_t, fields)
    return header, fields


def control_lights(lights, control_t, fields):
    """Rule 2: the lights at or after control as light@control+N, N whole seconds after it (by the records'
    own t; the first of a second wins - the light the sampler writes at control is +0). p12.light_phase =
    what the first later light's time was rounded by: ~0 when the sampler times its lights from control."""
    if not is_num(control_t):
        return
    taken = set()
    for t, body in lights:
        if not is_num(t) or t < control_t - 0.05:
            continue
        n = int(round(t - control_t))
        if n >= 1 and "p12.light_phase" not in fields:
            fields["p12.light_phase"] = round(t - control_t - n, 3)
        if n in taken:
            continue
        taken.add(n)
        flatten(body, "light@control+%d" % n, fields)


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
    """Every *.jsonl under folder -> [(path id, header, fields, file)]; a `rejected` folder (parity-drive's
    samples that were not ones) and `run-reports` are not entered."""
    out = []
    for dirpath, dirs, files in os.walk(folder):
        dirs[:] = sorted(d for d in dirs if d not in ("rejected", "run-reports"))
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


def blocked_diff(blocks):
    """(weighted mean of the per-block mean(t) - mean(v), weighted vanilla mean); weight n_v n_t / (n_v + n_t)."""
    num = den = vnum = 0.0
    for v, t in blocks:
        w = len(v) * len(t) / float(len(v) + len(t))
        mv = mean(v)
        num += w * (mean(t) - mv)
        vnum += w * mv
        den += w
    return num / den, vnum / den


def blocked_permutation_p(blocks, rounds=2000, seed=533):
    """Two-sided permutation p of blocked_diff with the side labels shuffled within each block (rule 4)."""
    rng = random.Random(seed)
    obs = abs(blocked_diff(blocks)[0])
    pools = [(list(v) + list(t), len(v), len(t), len(v) * len(t) / float(len(v) + len(t))) for v, t in blocks]
    den = sum(w for _p, _nv, _nt, w in pools)
    hits = 0
    for _ in range(rounds):
        num = 0.0
        for pool, nv, nt, w in pools:
            rng.shuffle(pool)
            sv = sum(pool[:nv])
            num += w * ((sum(pool) - sv) / nt - sv / nv)
        if abs(num / den) >= obs - 1e-12:
            hits += 1
    return (hits + 1) / float(rounds + 1)


def min_blocked_p(blocks):
    """The smallest two-sided p the blocked permutation can give: the observed labelling (and its mirror,
    when every block is balanced) out of the product of the blocks' splits."""
    splits = 1
    for v, t in blocks:
        splits *= math.factorial(len(v) + len(t)) // (math.factorial(len(v)) * math.factorial(len(t)))
    return min(1.0, (2.0 if all(len(v) == len(t) for v, t in blocks) else 1.0) / splits)


def blocked_bootstrap_ci(blocks, level=0.90, rounds=2000, seed=535):
    """Percentile bootstrap CI of blocked_diff, resampling within each block and side."""
    rng = random.Random(seed)
    diffs = []
    for _ in range(rounds):
        diffs.append(blocked_diff([([v[rng.randrange(len(v))] for _x in v], [t[rng.randrange(len(t))] for _x in t])
                                   for v, t in blocks])[0])
    diffs.sort()
    lo = diffs[int(math.floor((1 - level) / 2 * rounds))]
    hi = diffs[min(rounds - 1, int(math.ceil((1 + level) / 2 * rounds)) - 1)]
    return lo, hi


def judge_blocked(blocks, margin_frac=0.10, alpha=0.01, rounds=2000):
    """Verdict on one varying numeric field over several sites, the site as a block: [(vanilla values,
    tool values)] per site, both non-empty. As judge_random, on the weighted mean difference."""
    blocks = [(list(v), list(t)) for v, t in blocks if v and t]
    out = {"blocks": len(blocks), "n_v": sum(len(v) for v, _t in blocks), "n_t": sum(len(t) for _v, t in blocks)}
    if not blocks:
        out["verdict"] = "no block"
        return out
    diff, mv = blocked_diff(blocks)
    out.update({"v_mean": mv, "t_mean": mv + diff})
    margin = margin_frac * abs(mv)
    min_p = min_blocked_p(blocks)
    flat = set(x for v, t in blocks for x in v + t)
    if len(flat) == 1:
        p, lo, hi = 1.0, 0.0, 0.0   # one value everywhere: nothing to shuffle
    else:
        p = blocked_permutation_p(blocks, rounds)
        lo, hi = blocked_bootstrap_ci(blocks, rounds=rounds)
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


# ---------------------------------------------------------------- P12: over the sites (rules 3 and 4)

def pool_classify(vanilla_by_site):
    """{field: ("independent", value) | ("dependent", None) | ("random", None)} over a path's sites
    ({group: [vanilla samples]}): independent = the same value in every vanilla sample of every site;
    dependent = one value per site with 2+ samples, not the same everywhere; random = varies inside a
    site. Empty when no site has 2 vanilla samples (nothing is deterministic yet)."""
    if not any(len(vs) >= 2 for vs in vanilla_by_site.values()):
        return {}
    keys = set()
    for vs in vanilla_by_site.values():
        for s in vs:
            keys.update(s)
    out = {}
    for k in judged_keys(keys):
        varies = False
        every = []
        for vs in vanilla_by_site.values():
            vals = [value(s, k) for s in vs]
            if any(v != vals[0] for v in vals):
                varies = True
                break
            every.append(vals[0])
        if varies:
            out[k] = ("random", None)
        elif all(v == every[0] for v in every):
            out[k] = ("independent", every[0])
        else:
            out[k] = ("dependent", None)
    return out


def pool_table(pool):
    rows = OrderedDict((s, {"fields": 0, "independent": 0, "dependent": 0, "random": 0, "unordered": 0}) for s in SYSTEMS)
    for k, (kind, _v) in pool.items():
        r = rows[system_of(k)]
        r["fields"] += 1
        r["unordered" if unordered(k) else kind] += 1
    return rows


def compare_pooled(pool, vanilla_by_site, tool_by_site, margin=0.10, alpha=0.01, rounds=2000):
    """T vs V over a path's sites: site-independent fields exact against every tool sample (any site), the
    clocks against vanilla's spread over all sites, random numeric fields by the blocked permutation
    (sites with both sides); systems 8 / 10 and per-site values are left to the site tables."""
    rows = OrderedDict((s, defaultdict(int)) for s in SYSTEMS)
    findings = {"exact_diff": [], "different": [], "out of range": [], "n too small": []}
    shared = sorted(g for g in vanilla_by_site if tool_by_site.get(g))
    for k, (kind, val) in sorted(pool.items()):
        sysid = system_of(k)
        if sysid == "meta" or unordered(k):
            continue
        r = rows[sysid]
        if k in CLOCK_TOL:
            vvals = [value(s, k) for vs in vanilla_by_site.values() for s in vs]
            tvals = [value(s, k) for ts in tool_by_site.values() for s in ts]
            if vvals and tvals and all(is_num(v) for v in vvals + tvals):
                lo, hi = min(vvals) - CLOCK_TOL[k], max(vvals) + CLOCK_TOL[k]
                if any(not lo <= tv <= hi for tv in tvals):
                    r["out of range"] += 1
                    findings["out of range"].append((k, {"v_mean": mean(vvals), "t_mean": mean(tvals),
                                                         "n_v": len(vvals), "n_t": len(tvals)}))
                else:
                    r["in range"] += 1
            continue
        if kind == "independent":
            bad = [(g, value(s, k)) for g in sorted(tool_by_site) for s in tool_by_site[g] if value(s, k) != val]
            if bad:
                r["exact diff"] += 1
                findings["exact_diff"].append((k, val, bad[0][1], bad[0][0], len(bad)))
            else:
                r["exact match"] += 1
        elif kind == "dependent":
            r["by site"] += 1
        elif sysid in WITHIN_SITE:
            r["within site"] += 1
        else:
            blocks = [([value(s, k) for s in vanilla_by_site[g]], [value(s, k) for s in tool_by_site[g]]) for g in shared]
            if not blocks or not all(is_num(x) for v, t in blocks for x in v + t):
                r["by site"] += 1   # not numeric (or no site with both sides): the site tables' seen / unseen
                continue
            j = judge_blocked(blocks, margin, alpha, rounds)
            r[j["verdict"]] += 1
            if j["verdict"] in ("different", "n too small"):
                findings[j["verdict"]].append((k, j))
    return rows, findings


def phase_line(samples):
    """How a side's lights after control are timed: the spread of p12.light_phase over its samples."""
    ph = [s["p12.light_phase"] for s in samples if is_num(s.get("p12.light_phase"))]
    if not ph:
        return "no light after control"
    how = "timed from control" if max(abs(x) for x in ph) <= 0.05 else \
        "timed from the load - light@control+N is the nearest second, a clock-driven field carries up to 0.5 s of it"
    return "phase %.3f..%.3f s over %d sample(s): %s" % (min(ph), max(ph), len(ph), how)


def report_pooled(base, vanilla_by_site, tool_by_site, show, margin, alpha, rounds, log):
    """The "<path>@pooled" section; returns its result dict (None when there is nothing to pool)."""
    pool = pool_classify(vanilla_by_site)
    if len(vanilla_by_site) < 2 or not pool:
        return None
    vs = [s for g in vanilla_by_site for s in vanilla_by_site[g]]
    ts = [s for g in tool_by_site for s in tool_by_site[g]]
    name = base + "@pooled"
    log("\n== %s: %d site(s), %d vanilla sample(s) ==" % (name, len(vanilla_by_site), len(vs)))
    log("   lights after control, vanilla: " + phase_line(vs))
    rows = pool_table(pool)
    log("%-26s %8s %8s %8s %8s %9s" % ("system", "fields", "indep.", "by site", "random", "unordered"))
    for s, r in rows.items():
        if r["fields"]:
            log("%-26s %8d %8d %8d %8d %9d" % (s + " " + SYSTEM_NAMES[s], r["fields"], r["independent"], r["dependent"],
                                               r["random"], r["unordered"]))
    res = {"classes": rows, "sites": sorted(vanilla_by_site)}
    if not ts:
        return res
    trows, findings = compare_pooled(pool, vanilla_by_site, tool_by_site, margin, alpha, rounds)
    cols = ["exact match", "exact diff", "equivalent", "different", "undecided", "n too small", "in range",
            "out of range", "by site", "within site"]
    only = sorted(g for g in tool_by_site if g not in vanilla_by_site)
    log("\n-- %s: tool (%d sample(s), %d site(s)%s) vs vanilla (%d) --"
        % (name, len(ts), len(tool_by_site), ", %d vanilla has none of" % len(only) if only else "", len(vs)))
    log("   lights after control, tool: " + phase_line(ts))
    log("%-26s " % "system" + " ".join("%9s" % c[:9] for c in cols))
    for s, r in trows.items():
        if any(r.values()):
            log("%-26s " % (s + " " + SYSTEM_NAMES[s]) + " ".join("%9d" % r.get(c, 0) for c in cols))
    for kind in ("exact_diff", "different", "out of range", "n too small"):
        items = findings[kind]
        if not items:
            continue
        log("  %s: %d (first %d)" % (kind, len(items), min(show, len(items))))
        for it in items[:show]:
            if kind == "exact_diff":
                log("    %s  V=%s  T=%s  (%s, %d tool sample(s))" % (it[0], fmt(it[1]), fmt(it[2]), it[3], it[4]))
            else:
                j = it[1]
                log("    %s  V mean %.4g  T mean %.4g  %s%s" % (
                    it[0], j["v_mean"], j["t_mean"],
                    ("p %.4f over %d site(s)" % (j["p"], j["blocks"])) if "p" in j else "n %d/%d" % (j["n_v"], j["n_t"]),
                    ("  (smallest reachable p %.3g)" % j["min_p"]) if "min_p" in j else ""))
    res["tv"] = {"rows": trows, "counts": {k: len(v) for k, v in findings.items()}, "tool_only_sites": only}
    return res


def site_base(group):
    """'P12a' for 'P12a@site4'; None for a group that is not one site's (a path without sites, '@site?')."""
    m = re.match(r"^(.*)@site\d+$", group)
    return m.group(1) if m else None


# ---------------------------------------------------------------- report

def fmt(v):
    s = json.dumps(v) if not isinstance(v, str) else v
    return s if len(s) <= 60 else s[:57] + "..."


# The machine's state outside the game that changes what the game does (round 3, 2026-12-03): with the
# Steam client up SteamAPI initialises and the achievements / endgame events gain subscribers; without it
# they stay empty. Samples are compared only within one environment.
ENVIRONMENT = (("steam", "statics@load+5.Assembly-CSharp-firstpass.values.Steamworks.SteamAPI._initialized"),)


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


def report(vanilla, tool, path_filter=None, show=15, margin=0.10, alpha=0.01, log=print, rounds=2000):
    result = {}
    pooled = OrderedDict()   # P12: {path: ({site group: vanilla samples}, {site group: tool samples})}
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
        if site_base(p):
            pooled.setdefault(site_base(p), ({}, {}))[0][p] = vs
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
    for p in sorted(tby_path):
        if path_filter and p != path_filter and not p.startswith(path_filter + "@site"):
            continue
        if site_base(p) in pooled:
            pooled[site_base(p)][1][p] = [x[0] for x in tby_path[p]]
        if p not in by_path:
            log("\n!! %s: %d tool sample(s) and no vanilla sample - %s" % (
                p, len(tby_path[p]), "only the pooled site-independent fields judge them" if site_base(p) in pooled
                else "not compared"))
    for base, (vsites, tsites) in pooled.items():
        res = report_pooled(base, vsites, tsites, show, margin, alpha, rounds, log)
        if res:
            result[base + "@pooled"] = res
    return result


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--vanilla", required=True, help="folder of vanilla samples (searched recursively)")
    ap.add_argument("--tool", help="folder of tool samples")
    ap.add_argument("--path", help="only this path id (P1, P2, ...)")
    ap.add_argument("--tool-path", help="with --path: compare the tool's samples of this path id against vanilla's "
                                        "--path (P12c1 against P12a: the game after a death against a fresh start)")
    ap.add_argument("--rounds", type=int, default=2000, help="shuffles / resamples of the blocked permutation (P12 pooled)")
    ap.add_argument("--margin", type=float, default=0.10, help="equivalence margin, a share of the vanilla mean")
    ap.add_argument("--alpha", type=float, default=0.01, help="permutation p below which a field is different")
    ap.add_argument("--show", type=int, default=15, help="findings listed per kind")
    ap.add_argument("--json", help="write the tables here too")
    args = ap.parse_args(argv)
    vanilla = [x for x in load_dir(args.vanilla) if x[1].get("side") == "vanilla"]
    tool = [x for x in load_dir(args.tool) if x[1].get("side") == "tool"] if args.tool else None
    if not vanilla:
        print("parity-compare: no vanilla samples under %s" % args.vanilla)
        return 2
    if args.tool_path:
        if not args.path or tool is None:
            print("parity-compare: --tool-path needs --path (vanilla's path id) and --tool")
            return 2
        tool = [(args.path, h, f, name) for p, h, f, name in tool if p == args.tool_path]
        print("parity-compare: the tool's %s samples (%d) against vanilla's %s" % (args.tool_path, len(tool), args.path))
    res = report(vanilla, tool, args.path, args.show, args.margin, args.alpha, rounds=args.rounds)
    if args.json:
        with open(args.json, "w", encoding="utf-8") as f:
            json.dump(res, f, indent=1, default=str)
    return 0


if __name__ == "__main__":
    sys.exit(main())
