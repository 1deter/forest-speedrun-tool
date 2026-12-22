"""cab2.py: the run: a real bomb at the feet in the cabin, god mode on; finish by tp"""
from cab import *
from gm import god
p=os.path.getsize(q.LOG); R(["restart zzcab","wait 2.5"]); print("before",hp(),bld()); print("god",god(True))
R(["call %s Inventory.Equip 29 false"%LP,"wait 2"]); S("cb0",w=640); move(8,0,90); fire(); time.sleep(1.2); S("cb1",w=640); time.sleep(4); S("cb2",w=640); print("after blast",hp(),bld())
R(["tp -470 81 60","wait 1.5"]); print("\n".join(x[:260] for x in log(p,"Replay (props|sounds)|finished|xception|rror")))
