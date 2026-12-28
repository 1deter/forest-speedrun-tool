import sys,time;sys.path.insert(0,'scripts')
exec(open("C:/ForestCopies/t97/c.py").read())
t0=time.time()
for i in range(2):
    try: print(g.call("game",{"action":"launch","via":"exe"},timeout=90)[-120:]); break
    except Exception as x: print("ERR",str(x)[:200])
end=time.time()+60
while "#" not in "\n".join(run("type TitleScreen")[0].lines) and time.time()<end: time.sleep(1)
print("title after %.1f s"%(time.time()-t0)); time.sleep(2)
print(run("get static:UnityEngine.Screen width","get static:UnityEngine.Screen height")[0].lines); shot("title")
