def near():
    refind(); return [z[0] for z in inst(keep()["c"])[1] if "ERR" not in str(z[1]) and e2e.dist(e2e.parse_vec(z[1]),(974.71,61.73,-593.73))<2]
def q1(tag):
    q=g.run("restore e2e-tao-h2",timeout=120)[0]; time.sleep(2); refind(); c,o=inst(keep()["c"]); show(tag,q.error or "ok","case:",near(),"places",c,[z[0].split("SpawnS")[-1][-22:] for z in o])
for i in range(3): q1("quick %d"%i)
s.show(r,"e2e-tao-sap"); g.run(*jump(3.38),"wait 2"); q1("from the replay"); q1("quick after it")
