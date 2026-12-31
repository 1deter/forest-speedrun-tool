# as the first try's end.py: `tp` is refused in an official run, so the place is set by hand
from leave import *
import coop_checks as K
def lab(side,dx):
    x,y,z=K.VAULT
    side.do("set static:Cheats GodMode true","set static:Cheats NoEnemies true","set %s Transform.position %.2f,%.2f,%.2f"%(K.ME,x+dx,y,z),"wait 3")
    row=next(l for l in side.run("type SceneLoadTrigger all")[0][0] if "LoadEndgame" in l); door=re.search(r"#-?\d+",row).group(0)
    side.do("call %s GameObject.SetActive true"%door,"call %s SceneLoadTrigger.SetCanLoad true"%door,"call %s SceneLoadTrigger.ForceLoad"%door)
    C.until(side.name+": the lab loaded",60,lambda:"returned True" in "\n".join(side.run("call static:ForestOverlay.Game.EndgameLoader Settled")[0][0]))
    row=next(l for l in side.run("type activateEndCrash all")[0][0] if "TriggerFINISHGAME" in l); return re.search(r"#-?\d+",row).group(0)
def take(side,b): side.do("set %s activateEndCrash.enabled true"%b,"hold Take 1","wait 1.5","hold Take 1","wait 1.2"); print(side.name,"at the panel, view",side.get(K.ME,"Inventory.CurrentView"))
