t0=time.time()
r.window(*m.BIG)
r.g.run("tab close","call static:ForestOverlay.Game.MenuClose IfOpen","wait 0.8","select "+w19.SPOT,"wait 0.5")
w19.bind(r,"paint.paint","K"); r.g.run("go "+w19.SPOT,"wait 5"); r.real("move",0,20,0,30,0.02)
a=G("paint","Current.Count"); r.real("key",0.1,"25",0.5); r.g.run("wait 0.4"); b1=G("paint","Current.Count")
said=L.do(r,"do undo paint"); show("T2192.6 dots",a,b1,G("paint","Current.Count"),"said",said); show("again:",L.do(r,"do undo paint")); show("s",round(time.time()-t0)); t0=time.time()
# ESC levels by real keys
r.g.run("call %s Inventory.TogglePauseMenu"%w19.lib(r).ME,"wait 1"); K("3c",0.8); m.typed(r,"open settings deaths")
show("before",G("mainwindow","PanelOpen")); clk("dd","On death"); show("list",anyopen()); K("01",0.8); show("esc1 list, menu",anyopen(),G("mainwindow","PanelOpen")); K("01",0.8); show("esc2 menu, game menu",G("mainwindow","PanelOpen"),w19.menu(r))
r.g.run("tab close","call static:ForestOverlay.Game.MenuClose IfOpen","wait 0.8"); show("s",round(time.time()-t0)); t0=time.time()
# an upward list
o=P.load_file(e2e.ROOT/"tests"/"rounds"/"41_game_options.py","r41h"); o.open_options(r)
n=o.names(r); show(n)
for nm,i in sorted(n.items(),key=lambda q:-q[1])[:10]:
    try: o.open_list(r,i)
    except P.NotRead as e: continue
    side,cnt,top,bot=[o.of(r,f) for f in ("_dd._coverSide","_dd._pick.Count","_dd.MenuRect.y","_dd.MenuRect.yMax")]
    ch=o.choices(r); show(nm,"side",side,"count",cnt,"list",top,bot,ch[:4])
    if side not in ("0","-1","") and int(cnt)>2:
        r.shot("up-1"); w=[c for c in ch if c.strip()][-1][0].lower(); o.letters(r,w); r.shot("up-2")
        show("typed",w,"count",o.of(r,"_dd._pick.Count"),"side",o.of(r,"_dd._coverSide"),"list",o.of(r,"_dd.MenuRect.y"),o.of(r,"_dd.MenuRect.yMax"),"row",o.of(r,"_dd.Box.y"))
        r.g.run("call static:ForestOverlay.Core.Dropdown CloseAll","wait 0.3"); break
    r.g.run("call static:ForestOverlay.Core.Dropdown CloseAll","wait 0.3")
o.shut(r); show("s",round(time.time()-t0)); t0=time.time()
# a zone trigger: what the editor offers
s.show(r,w19.SPOT,s.EDIT); k=find("zone0","Rope") or find("zone0b",w19.SPLITS[0])
if k: r.real("click",0.1,int(k[0]+k[2]/2),int(k[1]+k[3]/2)); r.g.run("wait 0.6")
show([t[0].text for t in fr("zone1").texts()][16:]); show("s",round(time.time()-t0))
