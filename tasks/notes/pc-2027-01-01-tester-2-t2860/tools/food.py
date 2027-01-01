R33=r.shared("33_fires_food"); FA=R33.A
def stat():
    h=re.search(r"#-?\d+","\n".join(g.run("type GameStats 5000 all")[0].lines)); h=h.group(0) if h else None
    return [S.value(v) if not v.error else "ERR" for v in g.run("get %s GameStats._stats._cookedFood"%h,"get %s GameStats._stats._burntFood"%h,errors_ok=True)]
