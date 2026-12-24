from ob import *
R(probe("Kinds",D+"out/kinds.txt")); l=open(D+"out/kinds.txt",encoding="utf-8").read().splitlines(); print(len(l)); print([x for x in l if re.search("tair|Floor|WallEx|Gate|Door",x)][:14])
print(R("get %s OverlayPlugin._host._modules[practicerun]._replayBuildingsCfg.Value"%P)[0].lines)
