drop(57,-2.2,1.6); N=burnkill(); show("a second club fell",[v for v in N.values() if "Club" in v]); show("before RESTART",loose(30)); r.cheats(GodMode=True,NoEnemies=True); look("s3-before")
restart("s3-restart1"); show("all loose within 30 m",loose(30)); restart("s3-restart2",p=False)
