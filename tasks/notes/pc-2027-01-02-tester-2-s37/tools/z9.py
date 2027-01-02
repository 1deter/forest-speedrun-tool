# the zipline finished; then two walls of logs side by side, which a floor can rest on
k0=r.mark(); show(ln(P_("Build",621.75,-663.1,6),"wait 1.5")[0]); show("built",ln("find Ex_ZiplineBuilt")[0][-90:],"| unfinished left",ln("find Ghost_Ex_Zipline")[0][-60:],errs(k0)[:3]); g.run(P_("Stand",640,-642,270),"wait 1",*S.tilt(0)); r.shot("z9-a")
b.clean(r)
for Z in (-712,-707): show(Z,up("WallEx",660.0,float(Z),half=3))
yy=me(); g.run(P_("Stand",660,-718,0),"wait 1",*S.tilt(5)); r.shot("z9-b"); show(me(),ln("find Ex_WallBuilt")[0][-90:])
grid("z9",["z9-a","z9-b"],cols=2,box=(0,0,1,1),w=620)
