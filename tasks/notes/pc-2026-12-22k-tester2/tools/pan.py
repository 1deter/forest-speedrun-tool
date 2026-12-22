import b,subprocess,sys
def sh(n): subprocess.run([sys.executable,"mcp.py","screenshot","name="+n],capture_output=True)
def r(t):
    for c,l in b.run(t,40):
        if c[:4] in("call","get "): print(c.split("Pan ")[-1][:40],"|"," / ".join(l)[:420].split("returned ")[-1])
q="call static:RD10Pan "
sh("t8-p1")
r("\n".join([q+"Break",q+"Playing",q+"Pieces","wait 0.15",q+"Playing",q+"Pieces"])); sh("t8-p2")
r("\n".join(["wait 0.5",q+"Playing",q+"Desc",q+"Pieces","wait 1",q+"Back",q+"Find 39.47 82.01 668.9",q+"Desc","wait 0.3",q+"Pieces"])); sh("t8-p3")
for k in range(3): r("\n".join([q+"Break","wait 0.4",q+"Back",q+"Find 39.47 82.01 668.9",q+"Desc"]))
r(q+"Quiet\nget static:RD10Pan Snd.Count\nget static:RD10Pan Snd[0]\nget static:RD10Pan Snd[1]\nget static:RD10Pan Snd[2]\nget static:RD10Pan Snd[3]")
