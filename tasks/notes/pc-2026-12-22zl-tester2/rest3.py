import b,key,click,re,os,glob,time,subprocess,sys,quick
P="call static:RD611"; H="s-34a000000001"; ST="BepInEx_Manager OverlayPlugin._host._modules[practicerun]._timer.Store"; h,_=click.window()
D=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"+"\\"+H; FT="call static:ForestOverlay.Game.FrameTimer Spikes"
def run(sec,after):
    b.run("select %s\nrestart %s\nwaitidle 20\nwait .5"%(H,H),30); key.hold(h,0x57,.5)
    return b.run("\n".join(["wait .3","get static:UnityEngine.Time timeScale","tp 655 95.3 -686 0",P+"Kd Spawn amount_male=4 660 -680","wait 2",P+"Tr WakeAll 75","wait %d"%sec,FT,"tp 650 95.3 -664 0","wait .15",FT]+after),60)
pos=os.path.getsize(quick.LOG)
o=run(11,["restart "+H,"waitidle 20",FT]+["get static:UnityEngine.Time timeScale","get %s._toPack.Count"%ST,"get %s._ready.Count"%ST,"wait .4"]*14+[FT])
print("run going, timeScale",o[1][1][0][-14:])
v=[re.search(r"= ([\d.]+)",r[0])[1] for c,r in o[2:] if "Count" in c or "timeScale" in c]; print("timeScale/toPack/ready",[ "/".join(v[i:i+3]) for i in range(0,len(v),3)])
print([r[0][-150:] for c,r in o if c==FT][1:])
run(9,[]); subprocess.run([sys.executable,"mcp.py","game","action=close"],capture_output=True); time.sleep(1)
for f in sorted(glob.glob(D+r"\*")): print(os.path.basename(f),os.path.getsize(f))
for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"xception|\[Error|finished in",l): print("LOG",l[:150])
