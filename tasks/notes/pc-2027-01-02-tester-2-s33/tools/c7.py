# where the lit row goes when the line opens over the game's Options
def who(t): show(t,"lit",nm_(lit_()),ln("get static:UICamera hoveredObject","get static:UICamera selectedObject","get static:UICamera currentScheme","get static:UnityEngine.Input mousePosition","call %s KeyTarget"%OM))
o4.shut(r); shut(); o4.open_options(r,"gameplay"); hov(1500,980); to("Voice Count"); who("lit"); K("1c",.6); show("ENTER alone: list",ddo()); g.run("press Back","wait 0.4") if ddo()=="True" else None; who("after ENTER")
to("Voice Count"); K("35"); who("line open"); K("01"); show("line",OPEN()); K("01") if OPEN()=="True" else None; who("line shut")
K("1c",.6); show("ENTER: list",ddo(),"Options",o4.is_open(r))
