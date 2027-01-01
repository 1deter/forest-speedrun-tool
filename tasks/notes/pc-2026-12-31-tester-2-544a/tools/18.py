g.run("tp -186.83 53.45 1011.40","wait 3"); r.shot("18-cave"); show(d.here(r)); 
o=vals("get %s"%RU); show(o); show(*[l.strip()[:120]+"\n" for l in g.run("fields %s"%RU,errors_ok=True)[0].lines if re.search("cam|fly|free|view|yaw|pitch",l,re.I)][:60])
