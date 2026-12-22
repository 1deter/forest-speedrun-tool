"""nt3.py: replay paused at 27.02 as nt1; the moon as it is, turned to live's direction while drawn, then with exposure 2.5"""
from nt1 import *
import sys
L=["set static:Cheats GodMode true","restart s-51a000000003","waitidle 30","wait 2",X+"Rain off",X+"Tod 60","wait 1",W+"Watch C:/ForestCopies/x3/runs/dusk2.run s-51a000000003","wait 3",W+"View FirstPerson",W+"Seek 24","wait 3",X+"Pa true",W+"Seek 27.02","wait 2.5",N+"Dump r_flat","wait 0.4","shot n3a","get %s Instance.Moon.transform.eulerAngles"%A,"get %s Instance.Moon.transform.parent"%A]
L+=["call static:RD524Mn On 0.447 -0.895 0","wait 1",N+"Dump r_turned","wait 0.4","shot n3b","set static:PlayerPreferences GammaWorldAndDay 2.5","wait 1","shot n3c","set static:PlayerPreferences GammaWorldAndDay 2.3","call static:RD524Mn Off","wait 0.7","shot n3d"]
go(L,40)
