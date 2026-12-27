exec(open("C:/ForestCopies/t90/c.py").read())
at=(120.95,-121.31,-156.98); F=[l for l in open("tests/rounds/side_by_side.py",encoding="utf-8") if "FLARE" in l and "=" in l][0]
names,vals=F.split("=")[0].split(","),F.split("=")[1].split("#")[0].split(","); FL=int(vals[[n.strip() for n in names].index("FLARE")])
flares=lambda: re.findall(r"-?\d+",run("call %s Inventory.AmountOf %d false"%(ME,FL))[0].lines[0])[-1]
stand=lambda: run("tp %.2f %.2f %.2f 270"%(at[0]+1.5,-119.7,at[2]+.1),*tilt(45),"wait 0.8")
m=mark(); H=lambda: [run("get %s BreakCrate.health"%c[1])[0].lines[0].split("=")[1] for c in crates(at)]
def st(t): print("%-9s crates %s health %s | flares near %d, held %s | pieces %s"%(t,[c[::2] for c in crates(at)],H(),sum("Flare" in p[0] for p in picks(at,6)),flares(),[l for l in left() if "xplod" in l or "roken" in l]),flush=True); shot(t)
st("B0"); run("restore e2e-t90-A","wait 1"); stand(); st("B1w")
for i in (1,2,3):
    print("hits",axe(at,3)); 
    if i>1:
        r=subprocess.run([sys.executable,"scripts/sendinput.py","key","0.2","12","0.4"],capture_output=True); time.sleep(.8)
    st("B%db"%i); run("restore e2e-t90-A","wait 1"); stand(); st("B%dw"%(i+1))
print("\n".join(said(m,"crates:","CrateKeeper","xception","DestroyImmediate","[Error")))
sheet("B0","B1w","B1b","B2w","B2b","B3w","B3b","B4w")
