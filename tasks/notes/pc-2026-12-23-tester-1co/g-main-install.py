"""g.py <line>... : raw bridge lines to copy 2, prints replies"""
import sys,os
R="C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/optimistic-benz-9be221"
sys.path.insert(0,R+"/scripts"); import e2e
_c=e2e.Game.call
def _call(self,tool,args=None,*a,**k):
    if tool=="game" and (args or {}).get("action") in ("launch","restart"): args=dict(args,via="exe")
    return _c(self,tool,args,*a,**k)
e2e.Game.call=_call
if __name__=="__main__":
    for b in e2e.Game().run(*sys.argv[1:],errors_ok=True): print("> "+b.cmd); print("\n".join(b.lines)); b.error and print("ERR",b.error)
