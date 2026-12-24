from ob import *
m=t.log.mark(); w=lambda:re.search(r"= (\S+)",R("get static:ForestOverlay.Game.BuildWatch _worst")[0].lines[0]).group(1)
R("tab close"); print("before",w())
put("WallEx",650,-700,42,8,None); print("wall ten",w()); R("shot h1")
put("Floor",650,-667,11,18,True,9); print("floor",w()); R("shot h2")
put("Floor",690,-667,8,15,None); print("floor bp",w()); R("shot h3")
put("LeafShelter",636,-690,4,7,True,4); print("shelter",w()); put("Stairs",625,-676,4,8,True,9); print("stairs",w()); R("shot h4")
print("\n".join(l[25:250] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("Replay|valid|VALID|xception",l)))
sheet(["h1","h2","h3","h4"],2,"o2.jpg")
