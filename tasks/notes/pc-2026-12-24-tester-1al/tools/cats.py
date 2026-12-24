import urllib.request,urllib.error
tok=open("../../ltok.txt").read()
def put(i,name,extra,v=0):
    t="[category]\nid = %s\nname = %s\nversion = %d\ndifficulty = any\ncreative = any\nstatus = published\n%s"%(i,name,v,extra)
    r=urllib.request.Request("http://127.0.0.1:5085/api/admin/categories/"+i,data=t.encode(),method="PUT"); r.add_header("X-Admin-Token",tok); r.add_header("Content-Type","text/plain")
    try: x=urllib.request.urlopen(r); print(i,x.status,x.read()[:120])
    except urllib.error.HTTPError as x: print(i,x.code,x.read()[:300])
put("any","Any%","start = newgame\nsrc = cat1test/val1test\nend = event cave-enter\nrule = Start a new game and enter a cave.\nrule = No game changes.\n")
for i in("alpha","bravo"): put("zz-"+i,"ZZ "+i.title(),"start = newgame\nclock = control\nend = event first-input\n")
put("zz-spot","ZZ Spot","start = hand\nspot = s-00000000aaa1\nstarthash = "+"ab"*32+"\nend = event cave-enter\n")
