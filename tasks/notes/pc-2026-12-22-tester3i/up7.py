"""up7.py: the 20 Dec cave run of spot 'test' to the local site only (site5.B = 127.0.0.1)"""
import site5,re,urllib.error
assert site5.B.startswith("http://127.0.0.1")
seg="[segment]"+open("../keep/x5-segments.txt",encoding="utf-8-sig").read().split("id       = s-3a58ac22f1ef")[1].split("[segment]")[0].split("startstate")[0]
seg=seg.replace("[segment]","[segment]\nid       = s-3a58ac22f1ef",1); run=open("C:/ForestCopies/t10/runs/2f1ef__9.343.run",encoding="utf-8-sig").read()
run=re.sub(r"(?m)^runner\|.*$","runner|%s|tester"%site5.tok("rid"),run)
for _ in range(2):
    try: a=site5.req("POST","/api/runs","ForestOverlay segment 1\n\n"+seg.strip()+"\n\n[attempt]\n"+run,{"Content-Type":"text/plain","Authorization":"Bearer "+site5.tok("runner")}); print(a[0],a[1][:200]); break
    except urllib.error.HTTPError as e:
        m=e.read().decode(); print(e.code,m[:200]); r=re.search(r"the segment is ([0-9a-f]+)",m)
        if not r: break
        run=re.sub(r"(?m)^route\|.*$","route|"+r[1],run)
