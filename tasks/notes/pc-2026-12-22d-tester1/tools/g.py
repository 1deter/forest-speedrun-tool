import subprocess as S,json
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\pr107"
def m(tool,a=None):
    r=S.run(["dotnet",W+r"\tools\BridgeMcp\bin\Release\net8.0\forest-bridge-mcp.dll","--call",tool,json.dumps(a or {})],cwd=W,capture_output=True,text=True,encoding="utf-8")
    try: return json.loads(r.stdout)["content"][0]["text"]
    except Exception: return (r.stdout+r.stderr)[-800:]
def fresh(slot="1"):
    print(m("game",{"action":"restart","via":"exe"})[-160:]); print(S.run(["python","load.py",slot],capture_output=True,text=True).stdout[-160:])
if __name__=="__main__":
    import sys; print(m(sys.argv[1],json.loads(sys.argv[2]) if len(sys.argv)>2 else None))
