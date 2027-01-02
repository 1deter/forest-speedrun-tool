# 37's step 2 with the Church up: its blueprint's trigger lies 14 m from its root, so it is finished from farther off (reach 16)
if not hasattr(b,"put0"): b.put0=b.put
b.put=lambda r_,k,x1,z1,**h: b.put0(r_,k,x1,z1,**(dict(h,reach=16) if k=="Church" else h))
t1=time.time(); step("37_every_building","2"); b.put=b.put0; show("seconds",round(time.time()-t1))
