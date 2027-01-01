# step 4: a stew about 10 s in as a spot's start: RESTART at once, and again once it is done
def prep(r): litfire(); put_pot(); ingredient(); g.run("wait 1"); ingredient(True); g.run("wait 8",R33.home(r)); return []
R33.food_state(r,"e2e-t2860-ten",prep); show(food_line("e2e-t2860-ten"),clock_()); round_("1st","e2e-t2860-ten"); round_("2nd, it was done","e2e-t2860-ten",wait=0); show(clock_())
