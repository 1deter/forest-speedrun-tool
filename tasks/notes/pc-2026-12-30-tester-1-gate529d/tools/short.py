import re,sys
for l in open(sys.argv[1],encoding="utf-8"):
    m=re.match(r"(\w+) \{",l)
    if m:
        for k in ("RunRecorder.SampleActors","PracticeRunModule.TickReplayCamera","PracticeRunModule.DrawScreen","ReplayAnimals.BeforeCull"):
            v=re.findall('"'+re.escape(k)+r'": \[([\d.]+), ([\d.]+), (\d+)\]',l)
            if v and any(int(q[2]) for q in v): print("%-9s%-34s mean %s | worst %s"%(m[1],k,", ".join(q[0] for q in v),", ".join(q[1] for q in v)))
