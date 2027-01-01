pic("c9-now"); ql("q2"); ql("q3"); 
g.run("release all","restore ql26 load","wait 1",errors_ok=True,timeout=300); g.run("restore %s-src load"%SV,"wait 7",errors_ok=True,timeout=300); world("Full load")
