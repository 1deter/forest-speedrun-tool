import urllib.request,urllib.error
tok=open("../../ltok.txt").read()
def put(i,name,extra):
    t="[category]\nid = %s\nname = %s\nversion = 0\ndifficulty = any\ncreative = any\nstatus = published\n%s"%(i,name,extra)
    r=urllib.request.Request("http://127.0.0.1:5085/api/admin/categories/"+i,data=t.encode(),method="PUT"); r.add_header("X-Admin-Token",tok); r.add_header("Content-Type","text/plain")
    try: x=urllib.request.urlopen(r); print(i,x.status)
    except urllib.error.HTTPError as x: print(i,x.code,x.read()[:300])
for i in("alpha","bravo"): put("zz-"+i,"ZZ "+i.title(),"start = newgame\nclock = control\nend = event first-input\n")
print(urllib.request.urlopen("http://127.0.0.1:5085/api/categories").read()[:600])
