fuel(900); r.shot("21-own"); m=wc(); look("21-axe"); flyto("21-axe-fly",-184.3,55.4,1011.4); show("diff to empty hands, player/free",diff("21-axe-player","19-empty-player"),diff("21-axe-free","19-empty-free"))
end(); r.shot("21-esc0"); g.run("wait 1"); r.shot("21-esc1"); show("after ESC",burns(),lum("21-own"),lum("21-esc0"),lum("21-esc1"))
g.run("press Fire1","wait 0.35"); r.shot("21-swing"); g.run("wait 1.5"); r.shot("21-swung"); show(lum("21-swing"),lum("21-swung"),errs(m),rel(m,"Held lights"))
