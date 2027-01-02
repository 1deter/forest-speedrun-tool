# what hangs at the oar: who switches RaftPush on
h=big()[0][0][0]; show(*[l[:150] for l in g.run("inspect %s"%h,errors_ok=True)[0].lines][:30])
q=g.run("get %s Transform.parent"%h)[0]; p_=re.search(r"#-?\d+"," ".join(q.lines).split("=",1)[1]).group(0); show(*[l[:150] for l in g.run("inspect %s"%p_,errors_ok=True)[0].lines][:40])
