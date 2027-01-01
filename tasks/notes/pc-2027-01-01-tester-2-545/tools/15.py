grab("Greeble_Meds",2); beside(); T0=there("before WATCH"); B=compact("before WATCH:"); incave(5.6); g.run("wait 1"); compact("replay before its cave:"); g.run(TOG,"wait 3.5"); show("   played on to",st()["T"]); compact("in its cave:")
esc_cave(B,freeze=False,times=(2,6)); show("he",feet()); T1=there("after ESC"); show("   things:", "ALIKE" if T0==T1 else "DIFFER"); r.shot("15-after")
