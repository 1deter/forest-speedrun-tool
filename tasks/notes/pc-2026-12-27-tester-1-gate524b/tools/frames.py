# breaks by axe with the longest frame of each: frames.py <n>; Cave 7's flares crate
exec(open("C:/ForestCopies/t91/c8h.py").read())
S="call static:ForestOverlay.Game.FrameTimer Spikes"
def frame():
    run("set static:ForestOverlay.Game.FrameTimer SpikeMs 6",S); time.sleep(.1); run("wait .1",S)
    click(); time.sleep(.9); return re.findall(r"([\d.]+) ms \(frame","".join(run(S)[0].lines))
stand(); run("capture e2e-t91-C7","wait 1.5")
for i in range(3):
    stand(); base="".join(run(S,"wait .9",S)[2].lines); k=frame(); print("crates",len(crates(at)),"| no click, ms",re.findall(r"([\d.]+) ms \(frame",base)[:12],"| break, ms",sorted(map(float,k),reverse=True)[:5]); shot("F%d"%i)
    if i<2: run("restore e2e-t91-C7","wait 1.5")
run("set static:ForestOverlay.Game.FrameTimer SpikeMs 25"); print("\n".join(said(m,"Destroying","xception","CrateKeeper")))
