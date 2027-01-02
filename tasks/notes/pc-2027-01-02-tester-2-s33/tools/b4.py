# the same, the slider reached
o4.open_options(r,"gameplay"); q0=rowsv(); s0=slv(8)
for n_ in ("slider5","Voice Count"):
    to(n_); show(n_,lit_(),ln("get static:UICamera hoveredObject","get static:UICamera selectedObject","get static:TheForest.Utils.Input IsGamePad"))
    for k in (1,1,-1,-1): sop(k); show(k,"MUSIC",slv(8)[5],"VOICES",rowsv().get("Voice Count"),"lit",nm_(lit_()))
h_=re.search(r"#-?\d+"," ".join(ln("type GamepadInputToSelectedPopup 99999 max=3"))).group(0)
show(ln(*["call %s GamepadInputToSelectedPopup.%s"%(h_,q) for q in ("get_CurrentTarget","get_ForwardButton","get_BackwardButton")],"get %s GamepadInputToSelectedPopup.enabled"%h_,"get %s GameObject.activeInHierarchy"%h_))
show(q0==rowsv(),s0==slv(8))
