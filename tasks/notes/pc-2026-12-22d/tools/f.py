"""f.py <tool> [json]: one bridge MCP tool on this checkout's game. f.py - : raw lines from stdin."""
import subprocess,sys,json
D="tools/BridgeMcp/bin/Release/net8.0/forest-bridge-mcp.dll"
t=sys.argv[1]; a=sys.argv[2] if len(sys.argv)>2 else "{}"
if t=="-": t,a="run",json.dumps({"commands":[l for l in sys.stdin.read().splitlines() if l.strip()]})
r=subprocess.run(["dotnet",D,"--call",t,a],capture_output=True,text=True,encoding="utf-8",errors="replace")
try:
    for c in json.loads(r.stdout)["content"]:
        print(c.get("text","[image]")[-12000:])
except Exception: print(r.stdout[-6000:],r.stderr[-1500:])
