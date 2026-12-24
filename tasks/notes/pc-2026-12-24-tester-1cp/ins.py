import sys,importlib.util as u
from pathlib import Path
R="C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/kind-kowalevski-224aff"
sys.path.insert(0,R+"/scripts"); s=u.spec_from_file_location("ab",R+"/scripts/all-blueprints.py"); ab=u.module_from_spec(s); s.loader.exec_module(ab)
f=Path(sys.argv[1]); x,z,r=map(float,sys.argv[2].split(","))
for a in sys.argv[3:]:
    l=ab.things((f/(a+".txt")).read_text(encoding="utf-8")); print("==",a,len(l))
    for t in l:
        if ((t.p[0]-x)**2+(t.p[2]-z)**2)**.5<r: print("  ",t.sort,repr(t.mesh),t.verts,t.root[:46],[round(v,2) for v in t.p],t.mats[:24])
