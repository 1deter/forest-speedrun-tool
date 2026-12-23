"""rr.py <label>: 60 s of the same route in the open official run; frame times; then F12 ends it"""
from h import *
FT="static:ForestOverlay.Game.FrameTimer"; lab=sys.argv[1]; p=os.path.getsize(q.LOG); GCC="call static:System.GC CollectionCount 0"
INV="call static:TheForest.Utils.LocalPlayer Inventory."
R(["set "+FT+" SpikeMs 8",INV+"AddItem 80",INV+"AddItem 57","axis Vertical 1 .3","wait .5"])
leg=lambda a,yaw:["axis Vertical 1 2.4","axis Mouse_X %s 1.2"%yaw]+(["press Run 200"] if a=="run" else [])+["wait 1.2","press Jump","wait 1.4","press Crouch 60","wait .6","press Fire1","wait 1","press Fire1","wait .8"]
L=["call "+FT+" Spikes",q.FR,q.RT,GCC]
for i in range(8): L+=leg("run" if i%2 else "walk",0.5 if i%4<2 else -0.5)+([INV+"Equip %d false"%(80 if i%3 else 57),"wait .4"] if i%2 else ["press Lighter","wait .4"])
L+=["wait 8",q.FR,q.RT,GCC,"call "+FT+" Spikes","player"]
t=R(L,120); b=q.blocks(t); f0,f1=[q.num(x[1]) for x in b if x[0]==q.FR]; r0,r1=[q.num(x[1]) for x in b if x[0]==q.RT]; g=[q.num(x[1]) for x in b if x[0]==GCC]
time.sleep(2.2); l=[x for x in q.log_since(p).splitlines() if "Spikes: " in x and "Bridge" not in x][-1]; s=[int(a) for a,f in re.findall(r"(\d+) ms \(frame (\d+)",l) if int(f)>=f0+2]
print("%s: %.1f s, mean %.3f ms (%.0f fps), GC +%d, frames >= 8 ms: %d, longest %s"%(lab,r1-r0,1000*(r1-r0)/(f1-f0),(f1-f0)/(r1-r0),g[1]-g[0],len(s),sorted(s)[::-1][:12]),[x for x in t.splitlines() if "error" in x][:2])
from endc import end; end(lab)
