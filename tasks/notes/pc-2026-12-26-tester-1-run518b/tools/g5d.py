# step 5, second half: after a Full load cave restart, out and in again on foot through Cave 5's door
from g9in import *
L=Log2(); go_in(); time.sleep(6); look('door in +6'); go_out(284); time.sleep(8); look('out +8',pic='g5d-out'); go_in(); time.sleep(9); look('in again +9',pic='g5d-in'); logs_(L); sheet('g5d','g5d-out','g5d-in',w=640)
