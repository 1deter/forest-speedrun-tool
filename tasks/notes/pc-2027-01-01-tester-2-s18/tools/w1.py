CO=e2e.PLUGIN+" "+g.mod("collectibles")+"."
b("get %s_list.Total"%CO,"get %s_nature.Entries.Count"%CO,"get %s_passengers.Seats.Count"%CO,"get %s_book.Todo.Count"%CO,"get %s_passengers.FoundCount"%CO)
b("call %sTimerChoices"%CO); show([S.value(q) for q in g.run(*["get %s_choices[%d].Key"%(CO,i) for i in range(30)],errors_ok=True) if not q.error])
show("\n".join(g.run("fields %s"%(CO+"_passengers"),errors_ok=True)[0].lines)[:900]); show("\n".join(g.run("fields %s"%(CO+"_nature"),errors_ok=True)[0].lines)[:900])
