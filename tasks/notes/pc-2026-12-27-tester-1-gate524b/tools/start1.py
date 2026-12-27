# launch to the title, single player > load game by real clicks? the list by call, a picture
exec(open("C:/ForestCopies/t91/c.py").read())
print(g.call("game",{"action":"launch","via":"exe"})[-300:]); end=time.time()+90
while "#" not in "\n".join(run("type TitleScreen")[0].lines) and time.time()<end: time.sleep(1)
time.sleep(2); shot("s0")
