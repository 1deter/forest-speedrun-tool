grab("Greeble_Meds",1); grab("Greeble_Coins (1)",2); beside(); T0=there("before WATCH"); B=compact("before WATCH:"); old={n:v[0] for n,v in B.items()}; r.shot("14-before")
incave(); compact("in the replay's cave:"); show("   the old zones' own data, scene gone:",{n.replace("Greeble_",""):state(h) for n,h in old.items()})
esc_cave(B,times=(2,6)); show("he",feet()); T1=there("after ESC"); r.shot("14-after"); show("   things:", "ALIKE" if T0==T1 else "DIFFER")
