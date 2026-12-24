from ob import *
M="OverlayPlugin._host._modules[practicerun]"
R('call %s %s.EndReplayCamera "turned off" PutBack'%(P,M),"wait 1.5"); print(G.get(P,M+"._camOn")); R(probe("Stand",658,-698,0),"wait 1.2","shot l1"); R("shot l1"); import shutil; shots(Path(D+"shots"),["l1"]); from PIL import Image; Image.open(D+"shots/l1.png").convert("RGB").resize((960,540)).save(D+"shots/l1.jpg")
print("\n".join(l[25:260] for l in t.log.since(0).splitlines()[-12:] if "Bridge #" not in l))
