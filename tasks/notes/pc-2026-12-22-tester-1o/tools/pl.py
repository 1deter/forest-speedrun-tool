exec(open("rs2.py").read().split("for a in sys.argv")[0])
def pool(l):
    if os.environ.get("NOPOOL"): return
    try: n=G("static:ForestOverlay.Game.ReplayEnemies _pool._spawned.Count")
    except SystemExit: n="?"
    a=R(["get static:ForestOverlay.Game.ReplayEnemies _pool._spawned[%d].position"%i for i in range(min(60,int(re.search(r"\d+",n).group()) if re.search(r"^\d+$",n) else 0))]+["echo"])
    ps=[tuple(float(v) for v in m.split(",")) for m in re.findall(r"= \(([^)]*)\)",a)]; me=[float(v) for v in P().strip("()").split(",")]
    print("  pool spawned",n[:60],"within 100 m",sum(1 for x in ps if math.dist(x,me)<100),l,flush=True)
cn("now"); pool("now")
R(["restart zzt119w","wait 6"]); cn("plain"); pool("plain")
rep(.3); pool("4 s after RESTART"); S("pl-fail",w=960); time.sleep(8); cn("12 s after"); pool("12 s after")
R(["restart zzt119w","wait 6"]); cn("plain again"); pool("plain again")
