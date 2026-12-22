"""switch on, restart, past the 5 s window, into an unvisited cell: alpha of every unvisited cell nearby over time"""
import quick as q,re
SP=open("SURF").read()
M="BepInEx_Manager OverlayPlugin._host._modules[gamefixes]"
print("switch on:",q.bridge(["call %s.Perf.Toggle 19"%M,"call %s.Perf.IsOn 19"%M]).count("True"))
v={int(l.split()[0]):float(l.split(",")[3]) for l in open("cells-on.txt")}
# current cell of the test spot is visited; the hole in rows 8, columns 10-12 is inland
x,y=8,11
q.bridge(["restart "+SP,"wait 6"])
for (wx,wz) in ((x*175-1750+87,y*175-1750+87),(y*175-1750+87,x*175-1750+87)):
    P="#-301668 CaveMapDrawer._colors"
    c=["tp %d 200 %d"%(wx,wz)]
    ids=[x*21+y,y*21+x,8*21+10,8*21+12]
    for _ in range(30):
        c+=[q.RT]+["get %s[%d]"%(P,i) for i in ids]
    t=q.bridge(c+["status"],60); rows=[]
    for cmd,ls in q.blocks(t):
        if "realtime" in cmd: rows.append(["%.2f"%q.num(ls)])
        elif "_colors[" in cmd: rows[-1].append(re.search(r"([\d.]+)\)",ls[0]).group(1))
    print((wx,wz),re.findall(r"player \([^)]*\)",t)); last=None
    for r in rows:
        if r[1:]!=last: print(r); last=r[1:]
    q.bridge(["tp 428 78.48 -4","wait 1"])
