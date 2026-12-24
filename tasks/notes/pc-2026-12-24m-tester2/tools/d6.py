from z import *
import d4
# X: the slot both rounds start from
h=slot(); t0=time.time(); R(*save_lines(h)); saved(t0); slot_keep("meatX"); load(); time.sleep(1); bag(tag="X loaded")
z("call static:Mt2 Older 123 9 200"); R(*d4.RD("s0"),*save_lines(slot())); print("before the save",d4.rdb("s0"),flush=True); load(); bag(tag="NO REPLAY, loaded")
