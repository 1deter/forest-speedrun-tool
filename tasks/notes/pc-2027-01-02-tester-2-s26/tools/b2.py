# where the crane is
show(tuple(" | ".join(v.lines)[:700] or v.error for v in g.run("type CraneTrigger 200 max=10","type CraneArchitect 80 max=10","type Craft_Structure 60 max=10","find Crane","type DynamicFloor 80 max=6",errors_ok=True)))
