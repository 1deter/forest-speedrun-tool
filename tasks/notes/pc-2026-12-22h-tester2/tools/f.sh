#!/bin/bash
# f.sh <tool> [json] : bridge MCP --call from the worktree
cd /c/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/nervous-bhaskara-0c87ca
J="$2"; [ -z "$J" ] && J='{}'
timeout 110 dotnet tools/BridgeMcp/bin/Release/net8.0/forest-bridge-mcp.dll --call "$1" "$J" </dev/null
