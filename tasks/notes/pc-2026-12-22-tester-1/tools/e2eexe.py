"""e2eexe.py <checkout> <e2e args>: scripts/e2e.py with every game launch / restart made from the exe
(Steam refuses the install while the test copy runs)."""
import sys,os
W=sys.argv[1]; sys.path.insert(0,os.path.join(W,"scripts")); os.chdir(W); import e2e
C=[c for c in vars(e2e).values() if isinstance(c,type) and c.__module__=="e2e" and "call" in vars(c)]
for c in C:
    o=c.call
    def call(self,tool,args=None,*a,_o=o,**k):
        if tool=="game" and (args or {}).get("action") in ("launch","restart"): args=dict(args,via="exe")
        return _o(self,tool,args,*a,**k)
    c.call=call
sys.modules["e2e"]=e2e; sys.argv=["e2e.py"]+sys.argv[2:]; sys.exit(e2e.main())
