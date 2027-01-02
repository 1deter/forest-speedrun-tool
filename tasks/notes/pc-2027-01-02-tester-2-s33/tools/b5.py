# the picture of MUSIC stepped by the pad, then everything back; T-2199 9: the line over our menu, the pad's up, down, A and B
o4.open_options(r,"gameplay"); to("slider5"); sop(1); r.shot("b5"); show(slv(8)[5]); cr("b5-c","b5",(0,490,960,740),900)
g.run("call %s SetSlider 5 0.0945 test"%OM,"wait 0.3",errors_ok=True); i=o4.row(r,"Voice Count")
to("Voice Count")
for _ in range(4):
    if rowsv()["Voice Count"]=="128": break
    sop(1)
show("back",rowsv(),slv(8)); g.run("set static:TheForest.Utils.Input IsGamePad false"); o4.shut(r); show(o4.panels(r))
