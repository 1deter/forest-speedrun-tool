s.show(r,W); s.view(r,"Free"); over_(C0,3,8,25)
for t in (7.5,8,8.2,8.4,8.5,8.6,8.7,8.8,8.9,9.0,9.2,9.6):
    g.run(*s.stand(r,t)); l=[l for l in g.run("roots Actor_mutant_male max=20",errors_ok=True)[0].lines if "#" in l]; h=[re.search(r"#-?\d+",z).group(0) for z in l]
    show(t,[(z.split()[1][-24:],pos(k+"")) for z,k in zip(l,h)])
    if t in(8.5,8.7): pic("z-%g"%t)
x.leave(r)
