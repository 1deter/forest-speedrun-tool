"""bagrec.py <tag>: a run at t28 flat with the bag open: hovers, the mat, a craft; shots with the run's time; saved to out/<tag>.json"""
import b,re,sys,json,glob,os,quick
tag=sys.argv[1]; n=open("n.txt").read().strip(); P="call static:RD%sBag "%n; S="s-28a000000008"; F="C:/ForestCopies/t37/out/seen.txt"; LP="static:TheForest.Utils.LocalPlayer "; C="get BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder.Elapsed"
L=["uploads off","set static:Cheats GodMode true","set static:Cheats NoEnemies true","set static:TheForestAtmosphere Instance.TimeOfDay 30",P+"Give 57:6,53:5,34:10,33:5,42:6,37:3,91:20,60:5,94:1,79:1,49:3,109:3,56:1,114:6,145:1,123:2,104:6,95:1","select "+S,"restart "+S,"waitidle 20","wait .5",P+"Cams %s world"%F,"axis Vertical 1 .9","wait 1.2","tp 650 95.3 -684 0","wait 1"]
k=[0]; notes={}
def shot(note):
    nm="%s_%d"%(tag,k[0]); k[0]+=1; notes[nm]=note; L.extend([C,P+"Hov","shot "+nm,"wait .15"])
def hov(i,mat="false",j=0,note=None): L.extend([P+"Cur %d %s %d"%(i,mat,j),"wait .5"]); shot(note or "hover %d"%i)
def press(a): L.extend(["press "+a,"wait .5"])
L+=["call %sInventory.ToggleInventory"%LP,"wait 1.2"]; shot("open"); L+=[P+"Cams %s bag-open"%F,P+"Cogs %s empty-mat"%F]
for i in (80,53,57,145,123,95,109): hov(i)
hov(57); press("Combine"); L+=[P+"To 960 200","wait .3",P+"Cur 57 false 0","wait .4"]; press("Combine"); L+=[P+"Cur 53 false 0","wait .5"]; press("Combine"); L+=[P+"To 960 200","wait .6"]; shot("two sticks and a rock on the mat"); L+=[P+"Cogs %s grey-cog"%F,P+"AtCog %s grey-cog 25"%F]; L+=[P+"Items"]
hov(57,"true",0,"hover a stick on the mat"); press("Combine"); L+=[P+"To 960 200","wait .5"]; shot("one stick taken off"); hov(53,"true",0,"hover the rock on the mat"); press("Combine")
hov(57,"true",0); press("Combine"); L+=[P+"Items",P+"Cur 37 false 0","wait .5"]; press("Combine"); L+=[P+"Cur 33 false 0","wait .5"]; press("Combine"); L+=[P+"To 960 200","wait .6",]; shot("booze and cloth"); L+=[P+"Cog","wait .6"]; shot("hover the cog"); press("Combine"); shot("just crafted"); L+=[P+"To 960 200","wait 1.2"]; shot("made item"); L+=[P+"Items"]
L+=[P+"Labels C:/ForestCopies/t37/out/labels.txt"]
hov(71,"true",0,"hover the molotov"); press("Combine")
for i in (95,104,42,42,42,42,42): L+=[P+"To 960 200","wait .15",P+"Cur %d false 0"%i,"wait .3"]; press("Combine")
L+=[P+"To 960 200","wait .5"]; shot("club, sap, feathers"); L+=[P+"Cog","wait .5"]; shot("cog hovered"); press("Combine"); shot("upgrading"); L+=["wait 1.5"]; shot("upgraded"); hov(95,"true",0,"hover the upgraded club")
L+=["call %sInventory.ToggleInventory"%LP,"wait 1"]; shot("closed"); L+=["tp 650 95.3 -664 0","wait 2"]
pos=os.path.getsize(quick.LOG); T={}; cur=None; h=""
for c,r in b.run("\n".join(L),110):
    t=" / ".join(x for x in r if "__done" not in x)
    if c==C: m=re.search(r"= (-?[\d.]+)",t); cur=float(m[1]) if m else -1
    elif c==P+"Hov": h=t.split("returned ")[-1]
    elif c.startswith("shot"): nm=c.split()[1]; T[nm]=(cur,notes[nm],h); print(nm,T[nm])
    elif "rror" in t or "Items" in c or "none " in t or "Give" in c: print(c[-40:],t[:700])
R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"+"\\"+S
f=sorted(glob.glob(R+r"\*.run*"),key=os.path.getmtime)[-1]; json.dump({"T":T,"f":f},open("../out/%s.json"%tag,"w")); print(f,os.path.getsize(f))
for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"xception|\[Error|\[Warn|Replay |finished",l) and "Bridge:" not in l: print("LOG",l[:300])
