"""makes one unfinished (private) attempt on the local site as this install's runner; prints its id and who sees it, never the token"""
import cfg,json,secrets,urllib.request as u
b=cfg.rd(); s=cfg.find(b,"Site","Token"); tok=b[s[0]:s[1]].strip(); B="http://127.0.0.1:8791"
def h(m,p,j=None,t=None):
    r=u.Request(B+p,data=json.dumps(j).encode() if j is not None else None,method=m); r.add_header("Content-Type","application/json")
    if t: r.add_header("Authorization","Bearer "+t)
    try: x=u.urlopen(r); return x.status,x.read().decode()[:160]
    except u.HTTPError as e: return e.code,e.read().decode()[:160]
a="a-"+secrets.token_hex(8); print(a,h("POST","/api/attempts",dict(attempt=a,category="e2e-new-game",spot="newgame-e2e-new-game"),tok)); print("nobody signed in:",h("GET","/api/attempts/"+a)); print("owner:",h("GET","/api/attempts/"+a,None,tok)[0]); open("att.txt","w").write(a)
