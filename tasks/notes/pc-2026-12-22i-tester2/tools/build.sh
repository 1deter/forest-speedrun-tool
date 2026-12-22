#!/bin/bash
# build.sh <n>: a new assembly name each time, so the running game can load it
cd "$(dirname "$0")"; dotnet build -c Release -p:PName=GProbe$1 -o out -v q 2>&1 | grep -E 'error|Error' | sort -u | head; ls -la out/GProbe$1.dll
