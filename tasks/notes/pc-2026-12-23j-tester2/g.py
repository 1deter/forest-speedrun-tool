"""g.py <line>... : raw bridge lines to copy 2, prints replies"""
import sys,os
R="C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/priceless-goldwasser-342391"
sys.path.insert(0,R+"/scripts"); import e2e
assert "ForestCopies" in str(e2e.GAME_ROOT)
if __name__=="__main__":
    for b in e2e.Game().run(*sys.argv[1:],errors_ok=True): print("> "+b.cmd); print("\n".join(b.lines)); b.error and print("ERR",b.error)
