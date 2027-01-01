# the world stopped about 0.25 s after the placement: what of the new bodies is drawn, and where on the picture
q=g.run("release all","restore %s-src"%SN,"wait 0.1",*["get %s _it._all[%d].Body"%(PH,i) for i in (13,14,15)],"wait 0.45","set %s timeScale 0"%UT,"get %s time"%UT,"get %s PlacedTime"%SP,timeout=300)
try:
    H=[re.search(r"#-?\d+",str(b_.lines)).group(0) for b_ in q[3:6]]; show("stopped %.2f s after"%(S.number(q[8])-S.number(q[9])),H); pic("cold3")
    ty=[l.strip() for l in g.run("type mutantScriptSetup 70 max=20")[0].lines]; nm=[S.value(b_).strip('"') for b_ in g.run(*["get %s GameObject.name"%h for h in H])]; show("names",nm); show("all listed",[l[:90] for l in ty])
    for l in ty:
        h=re.match(r"(#-?\d+)\s+(\S+)",l)
        if not h: continue
        a=g.run("get %s Transform.position"%h.group(1),"get %s Animator.enabled"%h.group(1),"get %s mutantVis.animEnabled"%h.group(1),"get %s GameObject.activeInHierarchy"%h.group(1),errors_ok=True); p=nums(a[0]); s_=g.run("call static:UnityEngine.Camera main.WorldToScreenPoint %.2f,%.2f,%.2f"%(p[0],p[1]+1,p[2]),errors_ok=True)[0]
        show("  ","NEW" if any(l.split()[1].split("/")[0]==n for n in nm) else "old",h.group(2)[:60],[round(c,1) for c in p],"animator",S.value(a[1]),"vis",S.value(a[2]),"active",S.value(a[3]),"screen",str(s_.error or s_.lines)[:90])
finally: g.run("set %s timeScale 1"%UT)
