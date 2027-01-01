#!/bin/bash
# unpack.sh <spot>: its last run file, unpacked beside the temp files; prints its path
U=$(cygpath -u "$TEMP")/s9run/$1; rm -rf "$U"; mkdir -p "$U"; cp "$(ls C:/ForestCopies/2/BepInEx/config/ForestOverlay/runs/$1/*.run* | tail -1)" "$U/"
f=$(ls "$U"/*); [[ $f == *.fpk ]] && dotnet run --project tools/RunUnpack -- "$(cygpath -m "$f")" >&2; ls "$U"/*.run
