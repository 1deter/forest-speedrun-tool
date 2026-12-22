#!/bin/bash
# il.sh <cmd> <substr> [max lines]
"C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/awesome-kilby-e6e8e1/tools/ILScan/bin/Release/net8.0/ILScan.exe" $1 "$2" --asm "C:/ForestCopies/2/TheForest_Data/Managed/Assembly-CSharp.dll" | cut -c1-190 | head -${3:-60}
