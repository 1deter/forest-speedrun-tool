# the child's own words, and the file's lines that name the wall; the same look at the two other blueprints
import gzip
rf=raw(F4); show("file lines",len(rf),"KB",round(len("\n".join(rf))/1024)); open("C:/ForestCopies/s32-outline.txt","w").write("\n".join(l[:300] for l in rf if re.search("WallDefensive|Reinforce",l)))
b.clean(r); wall_(r,{}); stick_(r,{}); k=re.findall(r"#-\d+",[l for l in g.run("find Ghost_ExLog_WallDefensiveReinforcement")[0].lines if "#-" in l][0])[0]
q=[re.search(r"(#-\d+) [rs]\b",l).group(1) for l in g.run("inspect "+k)[0].lines if re.search(r"#-\d+ [rs]\b",l)]; show([ln(*["get %s %s"%(h,w_) for w_ in ("MeshFilter.sharedMesh.name","MeshFilter.sharedMesh.vertexCount","MeshRenderer.enabled","MeshRenderer.sharedMaterial.name","GameObject.layer")]) for h in (q[0],q[3])])
# while it stands: the whole hierarchy's identifiers; then the hole's cutter in the hands
g.run(P_("Stand",648,-760,0),"wait 1"); ln(P_("Make","FloorHole"),"wait .6"); show([l.strip()[:140] for l in g.run("find HoleCutter")[0].lines][:4]); ln(P_("Away"))
