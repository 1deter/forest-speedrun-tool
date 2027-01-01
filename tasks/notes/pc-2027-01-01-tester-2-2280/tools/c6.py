def prep(r): g.run("tp -553 -2.6 844 200","wait 1",*S.tilt(20)); show("before",full(enemies(60))); return ["tp -553 -2.6 844 200"]
try: C5.make_state(r,SV,CV,prepare=prep,narrow=True)
finally: show("after",full(enemies(60)))
show("file",[([round(c,1) for c in p_],t_,"asleep" if s_ else "awake") for p_,t_,s_ in filed(SV,60,CV)]); pic("cave-captured")
