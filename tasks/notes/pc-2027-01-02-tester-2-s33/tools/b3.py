# T-0996: the same with the game told that a pad is in the hands (IsGamePad), what KeyTarget and the popup's target are
TI="static:TheForest.Utils.Input"
show(ln("get %s IsGamePad"%TI,"set %s IsGamePad true"%TI,"get %s IsGamePad"%TI,"wait 0.3","get %s IsGamePad"%TI,"call %s GetAxisDown SetOption"%TI))
o4.open_options(r,"gameplay"); hov(1500,980); to("slider5"); s0=slv(8); q0=rowsv()
def sop(k): g.run("set %s IsGamePad true"%TI,"axis SetOption %d 0.2"%k,"wait 0.6",errors_ok=True)
for k in (1,1,-1,-1): sop(k); show(k,"MUSIC",slv(8)[5],"lit",nm_(lit_()),ln("get %s IsGamePad"%TI)[0][-12:])
show([l[:200] for l in ln("type GamepadInputToSelectedPopup 99999 max=3")])
to("Voice Count")
for k in (1,-1): sop(k); show(k,"VOICE COUNT",rowsv().get("Voice Count"),"lit",nm_(lit_()))
show(q0==rowsv(),s0==slv(8))
