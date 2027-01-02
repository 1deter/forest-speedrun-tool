show("at",S.PLACE.search(" ".join(g.run("get player Transform.position")[0].lines)) is not None, g.run("get player Transform.position")[0].lines)
step("30_plants_trees","1")
