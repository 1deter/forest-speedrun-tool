c8("second load of the open state"); 
F="static:ForestOverlay.Game.FrameTimer"; P="static:ForestOverlay.Game.PoolFade"; old=vals("get %s SpikeMs"%F)[0]; show("SpikeMs",old)
g.run("set %s SpikeMs 10"%F,"restore e2e-544-q1","wait 3",timeout=60)
res={"with":[],"without":[]}
try:
    for i in range(12):
        w="with" if i%2==0 else "without"; m=r.mark()
        q=g.run("set %s _off %s"%(P,"false" if w=="with" else "true"),"call %s Spikes"%F,"restore e2e-544-q1","wait 2","call %s Spikes"%F,timeout=60)
        t=" ".join(q[-1].lines); f=[int(a) for a in re.findall(r"(\d+) ms \(",t)]; res[w].append((tm(m)[0][0],max(f or [0]),sum(f),len(f)))
finally: g.run("set %s _off false"%P,"set %s SpikeMs %s"%(F,old.split()[0]))
for k,v in res.items(): show(k,"(done in, longest frame, all frames of 10 ms and more summed, how many):",v)
show("back:",vals("get %s _off"%P,"get %s SpikeMs"%F))
