"""m.py <1|2> <tool> [json]: the new MCP for the install (1) or the copy (2)"""
import subprocess as S,sys,json,time
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\serene-wescoff-b08774\.claude\worktrees\forest-game-2"
SP=r"C:\Users\user\AppData\Local\Temp\claude\s\102905818171\scratchpad"
def m(g,tool,a=None):
    dll=(SP+r"\mcp1" if g==1 else W+r"\tools\BridgeMcp\bin\Release\net8.0")+r"\forest-bridge-mcp.dll"
    r=S.run(["dotnet",dll,"--call",tool,json.dumps(a or {})],cwd=SP if g==1 else W,capture_output=True,text=True,encoding="utf-8")
    try: return json.loads(r.stdout)["content"][0]["text"]
    except Exception: return (r.stdout+r.stderr)[-800:]
if __name__=="__main__": print(m(int(sys.argv[1]),sys.argv[2],json.loads(sys.argv[3]) if len(sys.argv)>3 else None))
