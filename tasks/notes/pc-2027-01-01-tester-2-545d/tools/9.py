inn=lambda: g.get(LP,"IsInCaves"); b("player"); pic("9-now")
if inn()!="True":
    K("12",0.6); pic("9-took")
    try: r.until("in the cave",lambda: inn()=="True",12)
    except Exception as e: show(str(e)[:200])
g.run("wait 3"); b("player"); pic("9-in")
