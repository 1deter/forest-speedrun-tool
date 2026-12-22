"""night.py: the night's lights live (clock at 153, Dark on) and at the same hour in dusk2's replay"""
import b
A="static:TheForestAtmosphere"; P=["Instance.%s"%x for x in("TimeOfDay","Moon.intensity","Moon.enabled","MoonBrightness","MoonLightIntensity","Sun.intensity","Sun.enabled","DelayedTimeOfDay","CatchUpTimeOfDay")]
G=["get %s %s"%(A," ".join(P)),"get static:UnityEngine.RenderSettings ambientIntensity ambientSkyColor ambientLight","get static:Clock Dark"]
W="call static:RD513Rep "; X="call static:RD513Wp "
b.show(b.run("\n".join(["echo == live","set static:Cheats GodMode true",X+"Rain off","restart s-51a000000003","waitidle 30","wait 2",X+"Tod 86.5","axis Vertical 1 0.3","set %s Instance.GameTimeScale 20"%A,"wait 11","set %s Instance.GameTimeScale 12"%A,"wait 8","set %s Instance.GameTimeScale 0"%A,"wait 1"]+G+["shot ni0","set %s Instance.GameTimeScale 1"%A,"tp 650 96 -664 0","wait 1.5","echo == replay",W+"Watch C:/ForestCopies/x3/runs/dusk2.run s-51a000000003","wait 3",W+"View FirstPerson",X+"Pa true",W+"Seek 27.02","wait 3"]+G+["shot ni1",W+"Stop","wait 0.5","get static:Clock Dark"]),75))
