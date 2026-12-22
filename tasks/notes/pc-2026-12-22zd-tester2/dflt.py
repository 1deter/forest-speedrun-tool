import b,glob,re,sys
R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"; old=set(glob.glob(R+r"\**\*.run",recursive=True))
b.run("set static:Cheats GodMode true\nrestart s-16a000000001\nwaitidle 30\nwait 2\ntp 655 95.3 -688 0\nwait 5\nshot df\ntp 650 97 -620 180\nwait 2",60)
for f in set(glob.glob(R+r"\**\*.run",recursive=True))-old:
    t=open(f,encoding="utf-8-sig").read().splitlines(); print(f[-26:],len(t),"lines, enemy lines",sum(bool(re.match(r"x[a-z]*\|",l)) for l in t))
for l in open("C:/ForestCopies/2/BepInEx/LogOutput.log",encoding="utf-8",errors="replace"):
    if "Replay actors: rec" in l or "Replay actors: read" in l: print(l.strip()[:160])
print([l.strip() for l in open("C:/ForestCopies/2/BepInEx/config/com.deter.forestoverlay.cfg",encoding="utf-8-sig") if l.startswith("RecordActors")])
