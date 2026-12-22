from say import go
import b,re,sys
n=sys.argv[1]; O="static:ForestOverlay.Game.OptionMenus"
r=b.run('find "Button - GamePlay" 0 all max=12')
t=[x for _,l in r for x in l if "Button - GamePlay" in x and "/VR/" not in x and "[inactive]" not in x]
print(t); 
h=re.search(r"#-?\d+",t[0]).group(0)
b.run("call %s GameObject.SendMessage OnClick\nwait 1"%h)
r=b.run("\n".join("call %s Swatch %d"%(O,i) for i in range(56)))
row=[c.split()[-1] for c,l in r if any("returned True" in x for x in l)]; print("rows",row)
r=b.run("\n".join("call %s Shown %s"%(O,i) for i in row)); vis=[c.split()[-1] for c,l in r if any("returned True" in x for x in l)]; print("shown",vis)
i=vis[0]
go(f"""shot {n}-closed
set {O} _pendingFrame 999999999
set {O} _pending {i}
wait 0.6
call {O} get_ListOpen
shot {n}-open""")
