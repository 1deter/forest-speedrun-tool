exec(open("%s/tasks/notes/pc-2027-01-01-tester-2-546/tools/9a.py"%e2e.ROOT).read().split("on,q=")[0])
for tag,at_ in (("at the camp",BY),("at the camp",BY),("400 m away",FAR)):
    g.run("tp %.2f %.2f %.2f 270"%at_,"wait 4"); on,q=go9(["get "+W+"_before."+z for k in range(8) for z in ("Names[0]","Took[0]","Names[1]","Took[1]","Number")])
    v=[(c.cmd.split("_before.")[1],s.value(c)) for c in q if not c.error]; i=max(k for k,c in enumerate(v) if c[1]=="camp zones read") if any(c[1]=="camp zones read" for c in v) else None; show(tag,on,v[i:i+5] if i is not None else v[:8])
