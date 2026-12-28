# perf.py <tag> : start, first load, quick/full loads, a timed spot with W and R, WATCH and ESC; then the bottle, clean
exec(open("C:/ForestCopies/t93/s.py").read()); tag=sys.argv[1]; t0=time.time(); pics=[]
def p_(n): shot(tag+n); pics.append(tag+n)
def rk(*k): 
    r=subprocess.run([sys.executable,"scripts/sendinput.py","key",*map(str,k)],capture_output=True,text=True); 
    if r.returncode: print("KEY",k,(r.stdout+r.stderr)[-200:])
print(g.call("game",{"action":"launch","via":"exe"})[-70:]); end=time.time()+60
while "#" not in "\n".join(run("type TitleScreen")[0].lines) and time.time()<end: time.sleep(1)
print("title after %.1f s"%(time.time()-t0)); t1=time.time(); e2e.load_slot(e2e.Context(g,e2e.Log(),None),5); print("first load %.1f s"%(time.time()-t1))
run("set %s %s._asked.Value true"%(e2e.PLUGIN,g.mod("upload")),"set static:Cheats GodMode true","set static:Cheats NoEnemies true","tp 428 78 -4 0","wait 3"); N="e2e-t93-P"+tag
if sys.argv[2:]==["vsync"]: print([b.lines or b.error for b in run("get static:PlayerPreferences VSync","set static:PlayerPreferences VSync false","call static:PlayerPreferences Save","get static:PlayerPreferences VSync")])
run("capture "+N,"wait 1"); q=[]
for i in range(4): run("restore "+N,"wait 1")
t2=time.time(); run("restore "+N+" load","wait 1"); print("full load %.1f s"%(time.time()-t2)); p_("full")
run("set static:Cheats GodMode true","set static:Cheats NoEnemies true"); m=mark()
sid=" ".join(run("newspot e2e-t93-spot")[0].lines); print(sid); sid=re.search(r"s-[\w-]+",sid)[0]; b=vec("player Transform.position")
print(run("tp %.2f %.2f %.2f 0"%(b[0],b[1]+1,b[2]+14),"wait 1","setend")[2].lines)
run("restart "+sid,"wait 2.5"); rk("0.3","11","4.5"); time.sleep(1); p_("fin1"); rk("0.3","13","0.1"); time.sleep(2.5); rk("0.2","11","4.5"); time.sleep(1); p_("fin2")
rk("0.3","43","0.1"); time.sleep(2.5); p_("watch"); time.sleep(1); rk("0.3","01","0.1"); time.sleep(1.5); p_("esc")
for l in said(m,"inish","PB","Replay start","ttempt","xception","[Error"): print("  LOG",l[:230])
run("delspot"); sheet(*pics); L_=LOG.read_text("utf-8","replace")
print("quick loads ms",re.findall(r"restore '%s' in place: done in (\d+) ms"%N,L_)); print("modules/not found:",sorted(set(l[:200] for l in L_.splitlines() if re.search(r"not found|not confirmed|\[Warning|\[Error|xception",l) and "not found' 0" not in l and "Bridge #" not in l)))
print("total %.0f s"%(time.time()-t0))
