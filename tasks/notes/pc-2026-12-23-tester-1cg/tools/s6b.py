from s3 import *
pos=os.path.getsize(quick.LOG); F="C:/Users/user/AppData/Local/Temp/claude/s/007227396162/scratchpad/keep/ce/20261223_170854_42.275.run.fpk"
q(["shot r0"]); print(ask("~Rep Watch %s s-f2b06927450b"%F)[:90])
for _ in range(40):
    time.sleep(.5)
    if any(x in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace") for x in("Replay camera: on",)): break
time.sleep(4.5); q(["~Rep At 26.5 FirstPerson 1","wait .4","shot r1","~Rep Stop","wait 4","shot r2","call static:TheForest.Utils.LocalPlayer Inventory.AddItem 83 1 true false null","wait .6","shot r3","wait .1"],60)
print(val(q(["find ForestOverlay_Card"]))[:100]); log(pos,r"xception|\[Error|\[Warn|start state|estored|lines off|camera: (on|off)",200)
strip("r",["own before","replay 26.5 after reload","after ESC","picked up"],2,"s6b",(0,540,960,1080),700)
