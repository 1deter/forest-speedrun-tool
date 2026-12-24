from n import *; import shutil,hashlib
errs(); close(); time.sleep(2)
C=Path("C:/ForestCopies/2/BepInEx/config"); c=C/"com.deter.forestoverlay.cfg"; o=D/"config-start/com.deter.forestoverlay.cfg"
rd=lambda p:[l for l in p.read_text(encoding="utf-8").splitlines() if " = " in l and l[0]!="#"]
a,b=rd(o),rd(c); print("changed:",[(l.split(" = ")[0] if re.search("(?i)token|key|secret",l) else l) for l in b if l not in a],"| settings before/after",len(a),len(b))
q=C/"ForestOverlay/panels.txt"; print("panels.txt",hashlib.md5(q.read_bytes()).hexdigest()); q.unlink(); shutil.copy(o,c); print("config put back",o.read_bytes()==c.read_bytes())
s=Path(os.path.expanduser("~"))/"AppData/LocalLow/SKS/TheForest/0"; k=Path("C:/ForestCopies/saves-backup-t56-start/0")
A,B=[{str(p.relative_to(r)):p.read_bytes() for p in r.rglob("*") if p.is_file()} for r in(s,k)]; print("folder 0 differs from start:",sorted(x for x in set(A)|set(B) if A.get(x)!=B.get(x))[:8])
