import sys; sys.path.insert(0,"scripts")
import e2e
was=e2e.Game.call
def call(self,tool,args=None,timeout=900):
    if tool=="game" and (args or {}).get("action") in("launch","restart"): args=dict(args,via="exe")
    return was(self,tool,args,timeout)
e2e.Game.call=call
sys.argv=["e2e.py"]+sys.argv[1:]
sys.exit(e2e.main())
