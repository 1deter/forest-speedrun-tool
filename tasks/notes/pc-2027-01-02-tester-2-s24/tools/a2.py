import gzip
fs=x.files(r).runs("t1226-life"); show(len(fs),[str(f)[-60:] for f in fs][-3:])
R=raw("t1226-life"); show(len(R),sorted({l.split("|")[0][:8] for l in R})[:60]); show([l[:120] for l in R if "event:" in l][:20],[l[:120] for l in R if l[:2] in("y|","yn")][:20])
