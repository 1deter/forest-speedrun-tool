import json, sys, os, glob
from collections import Counter
base = sys.argv[1]; pat = sys.argv[2] if len(sys.argv) > 2 else "*.jsonl"
for side in ("vanilla", "tool"):
    seqs = Counter(); kinds = Counter(); n = 0
    for f in sorted(glob.glob(os.path.join(base, side, pat))):
        recs = [json.loads(l) for l in open(f, encoding="utf-8")]
        hv = [r for r in recs if r["type"] == "heavy"]
        if not hv: continue
        cs = hv[0]["enemy_detail"]["cannibals"]
        # families in list order: a new family starts at each leader (or a dist change)
        seq = []
        for c in cs:
            d = c["dist25"]
            if not seq or abs(seq[-1] - d) > 1 or "leader" in c["type"].split("+")[0:1]:
                seq.append(d)
        seqs[tuple(seq)] += 1; n += 1
        kinds[tuple(sorted(Counter(c["family_kind"] for c in cs).items()))] += 0
    print(side, "n", n)
    for s, k in seqs.most_common(8): print("   %2d x %s" % (k, list(s)))
