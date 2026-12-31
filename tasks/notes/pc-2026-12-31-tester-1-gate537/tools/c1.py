import math
def face(h):
    a=e2e.parse_vec(g.get("player","Transform.position")); q=e2e.parse_vec(g.get(h,"Transform.position"))
    g.run("tp %.2f %.2f %.2f %.0f"%(a[0],a[1]+.05,a[2],math.degrees(math.atan2(q[0]-a[0],q[2]-a[2]))%360),*s.tilt(8)); return round(e2e.dist(a,q),1)
r.cheats(NoEnemies=False)
