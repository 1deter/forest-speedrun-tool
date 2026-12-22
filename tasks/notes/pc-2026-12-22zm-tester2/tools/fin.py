"""fin.py <tag> <spot> <secs> [extra bridge lines ;;]: a run of about secs (walk out of the start, wait, teleport into the finish); shot of the finish screen"""
import b,sys
tag,sp,secs=sys.argv[1:4]; ex=sys.argv[4].split(";;") if len(sys.argv)>4 else []
L=["set static:Cheats GodMode true"]+ex+["select "+sp,"restart "+sp,"waitidle 20","wait .5","axis Vertical 1 .9","wait 1"]
if sp.startswith("s-29"): L+=["tp 650 95.3 -684 0"]
L+=["wait "+secs,"tp 650 95.3 -664 0","wait 1","shot "+tag,"wait .3","release all"]
for c,r in b.run("\n".join(L),60):
    if "rror" in " ".join(r): print(c,r[:2])
