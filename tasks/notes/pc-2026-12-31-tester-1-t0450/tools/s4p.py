import shutil
K="C:/ForestCopies/t136/keep/"; sv=e2e.CONFIG/"savestates"; (sv/"segments").mkdir(parents=True,exist_ok=True)
shutil.copyfile(K+"e2e-t450a-src.fosave",sv/"e2e-t450a-src.fosave"); shutil.copyfile(K+"e2e-t450a.fosave",sv/"segments"/"e2e-t450a.fosave")
e2e.segments(r.context(), x.clock(r).ends(f.spot(S,P1[0],P1[1],P1[2],start="event first-input",more="")))
g.run("tp %.2f %.2f %.2f 270"%P1,"wait 1")
