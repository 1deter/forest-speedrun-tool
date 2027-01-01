import collections
log=r.said(0); show([k[22:900] for k in log.splitlines() if "Replay things" in k or "Replay fires" in k][-3:])
show("errors at the start",[l[:230] for l in log.splitlines() if "[Error" in l or "Exception" in l][:6]); show("warnings",[l[:200] for l in log.splitlines() if "[Warning" in l and "Forest" in l][:6])
show(r.folder)
