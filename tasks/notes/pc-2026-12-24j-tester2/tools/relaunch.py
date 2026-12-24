import lib; from lib import *
print(str(G.call("game",{"action":"restart"}))[-300:])
for _ in range(90):
    try:
        r=G.run("shot title",errors_ok=True)
        if r: break
    except Exception as x: err=x
    time.sleep(2)
time.sleep(3); shots(lib.Path("C:/ForestCopies/t62"),["title"])
