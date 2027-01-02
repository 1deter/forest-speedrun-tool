# what eats the piece on a fire
R33.again(r,SC); eye_("x1"); h_=BB.of(r,"Cook",*FA)[0][0]; q=[l[:120] for l in g.run("inspect %s"%h_)[0].lines]; show(q[6:])
for c in re.findall(r"(#-?\d+) ","\n".join(q[q.index([v for v in q if "children" in v][0]):])) if any("children" in v for v in q) else []: show([l[:110] for l in g.run("inspect %s"%c)[0].lines][5:16])
