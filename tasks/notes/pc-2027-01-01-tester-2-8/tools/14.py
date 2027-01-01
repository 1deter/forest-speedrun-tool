# the site's rows beside the log's lines
import sqlite3
db=sqlite3.connect((P.Path(r.site.data)/"forest.db").as_uri()+"?mode=ro",uri=True); i=db.execute("SELECT id FROM perf_summaries WHERE kind='run' ORDER BY id DESC LIMIT 1").fetchone()
for t_ in ("perf_areas","perf_loads","perf_hitches"):
    c=db.execute("SELECT * FROM %s WHERE summary_id=? ORDER BY rowid"%t_,i); show(t_,[d[0] for d in c.description]); [show(" ",*q[1:]) for q in c.fetchall()]
db.close()
tx=open(str(r.folder/"perf-log.txt"),encoding="utf-8").read(); show("\n".join(l[24:330] for l in tx.splitlines() if re.search(r"Load timing|Spikes:|Load screen|Deaths?:|GC",l) and "Bridge" not in l))
