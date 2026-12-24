from h import *
import json
D="static:TheForest.Items.ItemDatabase _instance._items"; n=int(re.search(r"\d+",G(D+".Length")).group())
def many(paths):
    t=R(["get "+x for x in paths],90); return [ (m[0] or m[1]) for m in re.findall(r' = (?:"([^"]*)"|(\S+))',t)]
v=many(["%s[%d].%s"%(D,i,f) for i in range(n) for f in("_id","_name")]); N={int(v[i]):v[i+1] for i in range(0,len(v),2)}
L=json.load(open("rc.json")); RD="static:TheForest.Items.Craft.ReceipeDatabase _instance._receipes"
for i,(p,ty,k) in enumerate(L):
    nm=N.get(int(p),"?")
    if ty=="Craft" and re.search("axe|bomb|timed|molotov|health|spear",nm,re.I):
        g=many(["%s[%d]._ingredients[%d].%s"%(RD,i,j,f) for j in range(int(k)) for f in("_itemID","_amount")]); print(p,nm,[(int(g[a]),N.get(int(g[a])),g[a+1]) for a in range(0,len(g),2)])
print({k:x for k,x in N.items() if re.search("meat|berry|soda|snack|chocol|aloe|mushroom",x,re.I)})
