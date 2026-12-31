"""peek.py <picture.png> : reads the running copy while a round only waits on the log (nobody else uses the bridge then). Reads only."""
import os, sys
sys.path.insert(0, os.path.join(os.getcwd(), "scripts"))
import e2e
e2e.ensure_cli()
g = e2e.Game()
me = "static:TheForest.Utils.LocalPlayer"
for b in g.run("get static:TheForest.Utils.Scene FinishGameLoad", "get player Transform.position", "get %s IsInEndgame" % me, "get %s IsInCaves" % me,
               "get static:TheForest.Utils.Scene LoadSave", "type SceneLoadTrigger all max=8", "type LoadSave all", "type LoadingProgress all", "type setupGirlMutant all",
               "get static:UnityEngine.SceneManagement.SceneManager sceneCount", "get static:UnityEngine.Time timeScale",
               "shot " + os.path.abspath(sys.argv[1]), errors_ok=True):
    print(b.cmd[:80], "->", b.error or " | ".join(b.lines)[:700])
