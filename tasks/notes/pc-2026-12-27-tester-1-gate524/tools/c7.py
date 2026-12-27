src=open("C:/ForestCopies/t90/c6.py").read(); exec(src[:src.index('st("B0")')])
E=lambda: (subprocess.run([sys.executable,"scripts/sendinput.py","key","0.2","12","0.4"],capture_output=True),time.sleep(.7))
print(run("call %s Inventory.RemoveItem %d 6 false false"%(ME,FL),"wait .5")[0].lines, "held",flares())
wood=lambda:[(c[0],c[2]) for c in crates(at,5) if c[0]!="BreakableCrate_Flares"]
stand(); run("capture e2e-t90-C","wait 1"); st("C0w"); print("others",wood())
for i in (1,2):
    print("hits",axe(at,3)); st("C%db"%i)
    for h,n,p in [x for x in near("PickUp",8) if "Flare" in x[1]]:   # stand over each flare, look at it, real E
        run("tp %.2f %.2f %.2f 270"%(p[0]+.9,p[1]+1.3,p[2]),*tilt(50),"wait .5"); E()
    st("C%dt"%i); run("restore e2e-t90-C","wait 1"); stand(); st("C%dw"%i); print("others",wood())
print("hits",axe(at,3)); st("Dbroken"); run("capture e2e-t90-D","wait 1")
run("restore e2e-t90-C","wait 1"); stand(); st("DA1"); run("restore e2e-t90-D","wait 1"); stand(); st("DB"); run("restore e2e-t90-C","wait 1"); stand(); st("DA2")
print("\n".join(said(m,"crates:","CrateKeeper","xception","DestroyImmediate","[Error"))[:1500])
sheet("C0w","C1b","C1t","C1w","C2t","C2w","Dbroken","DA1","DB","DA2")
