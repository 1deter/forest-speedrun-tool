"""putcat.py: zz-fi on the local site 5085: new game, ends at cave-enter, with a speedrun.com source"""
import urllib.request as u,urllib.error
tok=open("../../ltok.txt").read()
t="[category]\nid = zz-fi\nname = ZZ first input\nversion = 1\nstatus = published\nstart = newgame\ndifficulty = any\ncreative = any\nmultiplayer = any\nclock = control\nend = event first-input\nsrc = zz000000\n"
import sys
if len(sys.argv)>1: t=t.replace("zz000000",sys.argv[1])
r=u.Request("http://127.0.0.1:5085/api/admin/categories/zz-fi",data=t.encode(),method="PUT"); r.add_header("X-Admin-Token",tok); r.add_header("Content-Type","text/plain")
try: x=u.urlopen(r); print(x.status,x.read()[:300])
except urllib.error.HTTPError as x: print(x.code,x.read()[:400])
