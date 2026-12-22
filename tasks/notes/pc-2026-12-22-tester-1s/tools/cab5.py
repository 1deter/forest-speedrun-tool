"""control: the live bomb at the feet, god mode off"""
from cab import *
from gm import god
p=os.path.getsize(q.LOG); print(god(False)); R(["restart zzcab","wait 2.5"]); R(["call %s Inventory.Equip 29 false"%LP,"wait 2","set %s Stats.Health 60"%LP,"set %s Stats.HealthTarget 60"%LP]); print(hp()); move(8,0,90); fire(); time.sleep(5.5); print("live blast",hp(),bld()); S("cl",w=640)
