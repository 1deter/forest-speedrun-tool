from h import *
GM="setting game.godmode %s"
ST=["get %s Stats.DeadTimes"%LP,"get %s Stats.Dead"%LP,"get static:UnityEngine.Time timeScale","get static:TheForest.Utils.LocalPlayer FpCharacter.enabled"]
def die():
    return R(["restart "+open("BASE").read(),"wait .6",GM%"false","wait .1","set static:Cheats GodMode false","set player PlayerStats.DeadTimes 0","call player PlayerStats.Hit 500 true Physical"])
def capture():
    """dies, waits until hanging"""
    die()
    for i in range(24):
        time.sleep(1); a=re.findall(r"= (\S+)",R(ST+["get player Transform.position"]))
        if a[0]=="1": break
    return i+1,a
if __name__=="__main__":
    p=os.path.getsize(q.LOG); print(capture()); time.sleep(3); print(P(),R(ST)[-500:]); S("dead",w=900)
