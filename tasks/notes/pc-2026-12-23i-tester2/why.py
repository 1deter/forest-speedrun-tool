import sys; from pathlib import Path
import importlib.util as u
R="C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/stoic-yalow-0335d7"; sys.path.insert(0,R+"/scripts")
s=u.spec_from_file_location("ab",R+"/scripts/all-blueprints.py"); ab=u.module_from_spec(s); s.loader.exec_module(ab)
if __name__!="__main__": sys.argv=[sys.argv[0],"."]+[]
D=Path(sys.argv[1])
for q in sys.argv[2:]:
    n,st=q.split(":"); a,b=[ab.things((D/("%s.%s.%s.txt"%(n,w,st))).read_text(encoding="utf-8")) for w in("run","now")]
    print("==",q,len(a),len(b))
    for what,t,d in ab.differences(a,b)[:7]: print("  ",what,t.sort,repr(t.mesh),t.verts,t.mats[:60],[round(v,2) for v in t.p],t.root[:60],str(d)[:120])
