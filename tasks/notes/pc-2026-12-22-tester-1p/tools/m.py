"""m.py <tool> [json]: a forest MCP tool for the install"""
import subprocess as S,sys,json
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\tester1-108"
def m(tool,a=None):
    r=S.run(["dotnet",W+r"\tools\BridgeMcp\bin\Release\net8.0\forest-bridge-mcp.dll","--call",tool,json.dumps(a or {})],cwd=W,capture_output=True,text=True,encoding="utf-8")
    try: return json.loads(r.stdout)["content"][0]["text"]
    except Exception: return (r.stdout+r.stderr)[-800:]
if __name__=="__main__": print(m(sys.argv[1],json.loads(sys.argv[2]) if len(sys.argv)>2 else None))
