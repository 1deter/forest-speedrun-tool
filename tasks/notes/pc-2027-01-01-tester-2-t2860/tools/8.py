# step 8: a Quick load's time with a pot on the fire and without, by turns; step 9: meat on the same fire
def meat(r): litfire(); R33.put_on(r,FA); g.run("wait 18",R33.home(r)); show("meat at the capture",R33.foods(r,FA)); return []
R33.food_state(r,"e2e-t2860-meat",meat); again_("e2e-t2860-meat"); show("9: RESTART",R33.foods(r,FA)); g.run("wait 15"); show("9: 15 s on",R33.foods(r,FA))
o={"e2e-t2860-young":[],SPOT:[]}
for k in range(6):
    for sid in o: mk=again_(sid); g.run("wait 1.2"); o[sid]+=[int(v) for v in re.findall(r"in place: done in (\d+) ms",r.said(mk))]
for sid,v in o.items(): show("8:",sid,v,"middle",sorted(v)[len(v)//2] if v else None)
