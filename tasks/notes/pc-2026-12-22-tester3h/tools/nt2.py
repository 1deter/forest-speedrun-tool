"""nt2.py: live at the replay's clock (153.456), place and view: hands empty, moon as rolled / as the replay's; lighter lit; the lighter's light held off"""
from nt1 import *
M=["set %s Instance.MoonBrightness 0.8672"%A,"set %s Instance.MoonLightIntensity 0.8672"%A]
P=["tp 649.95 95.3 -689.34 0","wait 1.5"]
D=lambda t:M+[N+"Dump "+t,"wait 0.3","shot nt_"+t,"wait 0.3"]
go([W+"Stop","wait 1","restart s-51a000000003","waitidle 30","wait 2",X+"Rain off","axis Vertical 1 0.2",I+"StashEquipedWeapon false",I+"StashLeftHand","set %s Instance.GameTimeScale 0"%A,X+"Tod 153.456"]+P+["wait 6",N+"Dump rolled","wait 0.3","shot nt_rolled"]+D("empty")+["press Lighter 4","wait 4"]+P+D("lighter")+[N+"Dark ighter","wait 1"]+D("lighteroff")+[N+"Dark none","press Lighter 4","wait 2"],90)
