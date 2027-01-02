#!/bin/bash
# unpack.sh <spot> <out>: the newest packed run of a spot as text in C:\ForestCopies\s24 (RunUnpack works on a copy, so the game's folder gets no second run)
f=$(ls -t "/c/ForestCopies/2/BepInEx/config/ForestOverlay/runs/$1/"*.fpk | head -1); cp "$f" /c/ForestCopies/s24/$2.run.fpk; rm -f /c/ForestCopies/s24/$2.run
dotnet run -c Release --no-build --project tools/RunUnpack -- C:/ForestCopies/s24/$2.run.fpk; grep -aE "^(yn|y|ye)\|" /c/ForestCopies/s24/$2.run | head -${3:-30}
