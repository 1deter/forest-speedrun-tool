"""mcp.py <tool> [key=value ...]: one bridge MCP --call from my checkout (.forest-root = copy 2)"""
import json, subprocess, sys
W = r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\awesome-mccarthy-d6b5c8"
args = {}
for a in sys.argv[2:]:
    k, v = a.split("=", 1)
    args[k] = v
r = subprocess.run(["dotnet", W + r"\tools\BridgeMcp\bin\Release\net8.0\forest-bridge-mcp.dll", "--call", sys.argv[1], json.dumps(args)],
                   cwd=W, stdin=subprocess.DEVNULL, capture_output=True, timeout=170)
print((r.stdout + r.stderr).decode("utf-8", "replace")[:3000])
