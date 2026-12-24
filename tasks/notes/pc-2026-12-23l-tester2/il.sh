# il.sh <Type::Method>... : compact IL, one body after another
export FOREST_MANAGED_PATH='C:\ForestCopies\2\TheForest_Data\Managed'
X=C:/Users/user/Documents/Claude/forest-speedrun-tool/.claude/worktrees/elegant-blackwell-12a766/tools/ILScan/bin/Debug/net8.0/ilscan.exe
for a in "$@"; do "$X" body "$a" | tr -d '\r' | grep -v '^#\|^$' | sed -E 's/TheForest\.[A-Za-z.]*\.//g; s/UnityEngine\.//g; s/System\.(Collections\.Generic\.)?//g; s/IL_0*([0-9a-f]+)/\1/g; s/^ +//; s/ldfld|ldsfld/ld/; s/callvirt|call /c /; s/ldarg\.0/this/' | awk '/^===/{print "";print;next}{printf "%s; ",$0}END{print ""}'; done
