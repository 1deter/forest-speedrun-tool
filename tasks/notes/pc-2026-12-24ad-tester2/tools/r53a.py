from r53 import *
R("select r5in"); run(); R("tab practice","wait .6"); cl(235,220); R("shot q1"); cl(1766,1022); time.sleep(.05); where("q2"); time.sleep(1.2); where("q3"); print("-- LOCAL")
run(); R("tab practice","wait .6"); cl(150,220); R("shot q4"); cl(1766,1022); where("q5"); time.sleep(.5)
print("-- another spot while it waits"); R("restart r5far"); time.sleep(.3); where("q6"); print("-- the spot in the air"); R("restart r5air"); time.sleep(.3); where("q7")
print("-- pause menu in the wait"); R("press Esc","wait 1","shot q8","press Esc","wait 1"); where("q9")
r=R("axis Vertical 1 1",*["player","get MainCamNew Transform.position"]*16); v=[re.search(r"\((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)",b.lines[0]) for b in r[1:]]; print("W: cam minus player, x/z:",[(round(float(b.group(1))-float(a.group(1)),2),round(float(b.group(3))-float(a.group(3)),2)) for a,b in zip(v[::2],v[1::2])])
q=["q%d"%i for i in range(1,10)]; shot(*q); sheet(q,"q.jpg",640,3)
