mk=r.mark(); q=g.run("type DrawingPickUp all max=3",errors_ok=True)[0]; h=[re.search(r"#-?\d+",l).group(0) for l in q.lines if "Drawing_10" in l][0]
show("main effect",[a_.lines[-1:] or a_.error for a_ in g.run("call %s DrawingPickUp.MainEffect"%h,"wait 0.9",errors_ok=True)],T_(),st4()); r.shot("v6-got"); g.run("wait 0.6"); show(T_(),st4())
listpic("v6-list","^(10 |2A|1 / |2 / |3 / |4 / )")
g.run(*GO(598.94,69.3,940.89,104),"set %s MainRotator.targetAngles 0,104,0"%LP,"set %s MainRotator.followAngles 0,104,0"%LP,"wait 5",errors_ok=True); show("door",S.value(g.run("get player Transform.position")[0]),C.facing(r)); r.shot("v6-door")
