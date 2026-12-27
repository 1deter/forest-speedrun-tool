exec(open("C:/ForestCopies/t90/c8h.py").read())
print(sys.argv, run("status")[0].lines[:3])
run("restore e2e-t90-C7 load","wait 2","set static:Cheats GodMode true","set static:Cheats NoEnemies true"); stand()
S="call static:ForestOverlay.Game.FrameTimer Spikes"; run("set static:ForestOverlay.Game.FrameTimer SpikeMs 6"); b=mark()
print("before",crates(at)); run(S); click(); time.sleep(.9); print("frames",re.findall(r"([\d.]+) ms \(frame","".join(run(S)[0].lines))); time.sleep(1); print("after",crates(at)); shot(sys.argv[1])
run("restore e2e-t90-C7","wait 1.5"); print("quick load",crates(at)); 
time.sleep(1); print("\n".join(said(b,"Destroying","xception")) or "no Unity error")
