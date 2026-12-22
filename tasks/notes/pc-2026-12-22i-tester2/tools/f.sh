#!/bin/bash
# f.sh <tool> [json] : bridge MCP --call from the worktree
cd /c/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/objective-curran-f22525
J="$2"; [ -z "$J" ] && J='{}'
timeout 110 dotnet tools/BridgeMcp/bin/Release/net8.0/forest-bridge-mcp.dll --call "$1" "$J" </dev/null
