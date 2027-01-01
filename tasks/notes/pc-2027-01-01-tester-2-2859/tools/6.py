SID="e2e-t1254-clean"
g.run("restore %s-src load"%SID,timeout=300); g.run("wait 1"); restart("cfull1",pics=True,sid=SID)
