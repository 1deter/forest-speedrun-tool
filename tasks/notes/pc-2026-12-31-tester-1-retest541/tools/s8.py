r.restart_game(); show("restarted", e2e.in_game(g)); show("cfg", [l for l in e2e.CFG.read_text(encoding="utf-8-sig").splitlines() if l.startswith(("SeparateMouseXY","SensitivityUnit","MouseDpi"))])
