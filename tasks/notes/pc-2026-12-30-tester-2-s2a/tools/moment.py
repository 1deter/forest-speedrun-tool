SID="e2e-r35-skin2"
mark=s.show(r,SID); s.view(r,"FirstPerson")
def mats():
    out=[]
    for l in lines("type SkinnedMeshRenderer all max=600"):
        if re.search("deer",l,re.I) and "ForestOverlay" in l and "[inactive]" not in l:
            h=re.match(r"\s*(#-?\d+)",l).group(1)
            q=g.run("get %s SkinnedMeshRenderer.enabled"%h,"get %s SkinnedMeshRenderer.sharedMaterial.name"%h,errors_ok=True)
            out.append((l.strip()[:110],[(a.error or a.lines[0].split("=")[-1]).strip() for a in q]))
    return out
for t in (15.60,15.72,15.94,16.10,15.60):
    g.run(*s.stand(r,t)); show(t, mats()); 
    if t in (15.72,15.94): pic("skin-at-%.2f"%t)
s.over(r,mark)
